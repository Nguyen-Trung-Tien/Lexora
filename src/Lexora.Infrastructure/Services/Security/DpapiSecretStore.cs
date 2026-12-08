using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Lexora.Application.Interfaces.Security;
using Lexora.Domain.Common;

namespace Lexora.Infrastructure.Services.Security;

/// <summary>
/// Windows DPAPI (CurrentUser scope) implementation of <see cref="ISecretStore"/>.
/// Encrypts secrets via native crypt32.dll CryptProtectData and stores ciphertext
/// in %LocalAppData%/Lexora/secrets/ using <see cref="IFileSystemGuard"/>.
/// </summary>
public sealed class DpapiSecretStore : ISecretStore
{
    private const int CryptProtectUiForbidden = 0x1;

    private readonly string _secretsDirectory;
    private readonly IFileSystemGuard _fileSystemGuard;

    public DpapiSecretStore(IFileSystemGuard fileSystemGuard, string? baseDirectory = null)
    {
        _fileSystemGuard = fileSystemGuard ?? throw new ArgumentNullException(nameof(fileSystemGuard));
        _secretsDirectory = Path.GetFullPath(baseDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lexora",
            "secrets"));
    }

    public async Task<Result<bool, AppError>> SetSecretAsync(
        string key,
        string value,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(key) || value is null)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        if (!OperatingSystem.IsWindows())
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermDpapiFailed));
        }

        var pathResult = ResolveSecretPath(key);
        if (pathResult.IsFailure)
        {
            return Result<bool, AppError>.Failure(pathResult.Error);
        }

        var writeCheck = _fileSystemGuard.ValidateDirectoryWriteAccess(_secretsDirectory);
        if (writeCheck.IsFailure)
        {
            return Result<bool, AppError>.Failure(writeCheck.Error);
        }

        var plainBytes = Encoding.UTF8.GetBytes(value);
        if (!TryProtect(plainBytes, out var protectedBytes))
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermDpapiFailed));
        }

        var targetPath = pathResult.Value;
        var tempPath = targetPath + $".{Guid.NewGuid():N}.tmp";

        try
        {
            await File.WriteAllBytesAsync(tempPath, protectedBytes, cancellationToken).ConfigureAwait(false);
            File.Move(tempPath, targetPath, overwrite: true);
            return Result<bool, AppError>.Success(true);
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(tempPath);
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.InternalTaskCancelled));
        }
        catch (UnauthorizedAccessException)
        {
            TryDeleteFile(tempPath);
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermWriteDenied));
        }
        catch (IOException)
        {
            TryDeleteFile(tempPath);
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoFileLocked));
        }
        finally
        {
            Array.Clear(plainBytes);
        }
    }

    public async Task<Result<string?, AppError>> GetSecretAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(key))
        {
            return Result<string?, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        if (!OperatingSystem.IsWindows())
        {
            return Result<string?, AppError>.Failure(AppError.Create(ErrorCodes.OsPermDpapiFailed));
        }

        var pathResult = ResolveSecretPath(key);
        if (pathResult.IsFailure)
        {
            return Result<string?, AppError>.Failure(pathResult.Error);
        }

        var targetPath = pathResult.Value;
        if (!File.Exists(targetPath))
        {
            return Result<string?, AppError>.Success(null);
        }

        try
        {
            var protectedBytes = await File.ReadAllBytesAsync(targetPath, cancellationToken).ConfigureAwait(false);
            if (!TryUnprotect(protectedBytes, out var plainBytes))
            {
                return Result<string?, AppError>.Failure(AppError.Create(ErrorCodes.OsPermDpapiFailed));
            }

            try
            {
                return Result<string?, AppError>.Success(Encoding.UTF8.GetString(plainBytes));
            }
            finally
            {
                Array.Clear(plainBytes);
            }
        }
        catch (OperationCanceledException)
        {
            return Result<string?, AppError>.Failure(AppError.Create(ErrorCodes.InternalTaskCancelled));
        }
        catch (IOException)
        {
            return Result<string?, AppError>.Failure(AppError.Create(ErrorCodes.IoFileLocked));
        }
    }

    public Task<Result<bool, AppError>> DeleteSecretAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(key))
        {
            return Task.FromResult(Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput)));
        }

        var pathResult = ResolveSecretPath(key);
        if (pathResult.IsFailure)
        {
            return Task.FromResult(Result<bool, AppError>.Failure(pathResult.Error));
        }

        try
        {
            if (File.Exists(pathResult.Value))
            {
                File.Delete(pathResult.Value);
            }
            return Task.FromResult(Result<bool, AppError>.Success(true));
        }
        catch (UnauthorizedAccessException)
        {
            return Task.FromResult(Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermWriteDenied)));
        }
        catch (IOException)
        {
            return Task.FromResult(Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoFileLocked)));
        }
    }

    private Result<string, AppError> ResolveSecretPath(string key)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(key.Trim()));
        var fileName = Convert.ToHexString(hashBytes).ToLowerInvariant() + ".dpapi";
        return _fileSystemGuard.ResolveSafePath(_secretsDirectory, fileName);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    private static bool TryProtect(byte[] plainBytes, out byte[] protectedBytes)
    {
        protectedBytes = [];
        var inBlob = default(DataBlob);
        var outBlob = default(DataBlob);

        try
        {
            inBlob.cbData = plainBytes.Length;
            inBlob.pbData = Marshal.AllocHGlobal(Math.Max(1, plainBytes.Length));
            if (plainBytes.Length > 0)
            {
                Marshal.Copy(plainBytes, 0, inBlob.pbData, plainBytes.Length);
            }

            if (!CryptProtectData(ref inBlob, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob))
            {
                return false;
            }

            protectedBytes = new byte[outBlob.cbData];
            Marshal.Copy(outBlob.pbData, protectedBytes, 0, outBlob.cbData);
            return true;
        }
        finally
        {
            if (inBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(inBlob.pbData);
            if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
        }
    }

    private static bool TryUnprotect(byte[] protectedBytes, out byte[] plainBytes)
    {
        plainBytes = [];
        var inBlob = default(DataBlob);
        var outBlob = default(DataBlob);

        try
        {
            inBlob.cbData = protectedBytes.Length;
            inBlob.pbData = Marshal.AllocHGlobal(Math.Max(1, protectedBytes.Length));
            if (protectedBytes.Length > 0)
            {
                Marshal.Copy(protectedBytes, 0, inBlob.pbData, protectedBytes.Length);
            }

            if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, out outBlob))
            {
                return false;
            }

            plainBytes = new byte[outBlob.cbData];
            Marshal.Copy(outBlob.pbData, plainBytes, 0, outBlob.cbData);
            return true;
        }
        finally
        {
            if (inBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(inBlob.pbData);
            if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DataBlob
    {
        public int cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        ref DataBlob pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DataBlob pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DataBlob pDataIn,
        IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DataBlob pDataOut);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr hMem);
}
