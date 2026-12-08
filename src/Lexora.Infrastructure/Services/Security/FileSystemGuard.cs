using System.Text;
using Lexora.Application.Interfaces.Security;
using Lexora.Domain.Common;

namespace Lexora.Infrastructure.Services.Security;

/// <summary>
/// Enforces path traversal protection, 20MB import payload limits, write permission checks,
/// 16-byte SQLite header verification, and dynamic ORDER BY column whitelisting.
/// </summary>
public sealed class FileSystemGuard : IFileSystemGuard
{
    private static readonly byte[] SqliteMagicHeader =
    [
        0x53, 0x51, 0x4C, 0x69, 0x74, 0x65, 0x20, 0x66,
        0x6F, 0x72, 0x6D, 0x61, 0x74, 0x20, 0x33, 0x00
    ];

    public Result<string, AppError> ResolveSafePath(string baseDirectory, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(baseDirectory) || string.IsNullOrWhiteSpace(targetPath))
        {
            return Result<string, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        try
        {
            var canonicalBase = Path.GetFullPath(baseDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var canonicalBaseWithSep = canonicalBase + Path.DirectorySeparatorChar;

            var combined = Path.IsPathRooted(targetPath)
                ? targetPath
                : Path.Combine(canonicalBase, targetPath);

            var fullTarget = Path.GetFullPath(combined);

            if (!IsWithinBase(fullTarget, canonicalBase, canonicalBaseWithSep))
            {
                return Result<string, AppError>.Failure(AppError.Create(
                    ErrorCodes.IoPathTraversalBlocked,
                    details: new Dictionary<string, object?> { ["target"] = targetPath }));
            }

            // Verify symlink/reparse-point final target if it already exists on disk
            if (File.Exists(fullTarget))
            {
                var fileInfo = new FileInfo(fullTarget);
                var resolved = fileInfo.ResolveLinkTarget(returnFinalTarget: true);
                if (resolved != null && !IsWithinBase(Path.GetFullPath(resolved.FullName), canonicalBase, canonicalBaseWithSep))
                {
                    return Result<string, AppError>.Failure(AppError.Create(ErrorCodes.IoPathTraversalBlocked));
                }
            }
            else if (Directory.Exists(fullTarget))
            {
                var dirInfo = new DirectoryInfo(fullTarget);
                var resolved = dirInfo.ResolveLinkTarget(returnFinalTarget: true);
                if (resolved != null && !IsWithinBase(Path.GetFullPath(resolved.FullName), canonicalBase, canonicalBaseWithSep))
                {
                    return Result<string, AppError>.Failure(AppError.Create(ErrorCodes.IoPathTraversalBlocked));
                }
            }

            return Result<string, AppError>.Success(fullTarget);
        }
        catch (Exception)
        {
            return Result<string, AppError>.Failure(AppError.Create(ErrorCodes.IoPathTraversalBlocked));
        }
    }

    public Result<bool, AppError> ValidateImportFileSize(string filePath, long maxBytes = 20L * 1024 * 1024)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        if (!File.Exists(filePath))
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoFileNotFound));
        }

        var info = new FileInfo(filePath);
        if (info.Length > maxBytes)
        {
            return Result<bool, AppError>.Failure(AppError.Create(
                ErrorCodes.IoPayloadTooLarge,
                details: new Dictionary<string, object?>
                {
                    ["sizeBytes"] = info.Length,
                    ["maxBytes"] = maxBytes
                }));
        }

        return Result<bool, AppError>.Success(true);
    }

    public Result<bool, AppError> ValidateDirectoryWriteAccess(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        try
        {
            Directory.CreateDirectory(directoryPath);
            var probePath = Path.Combine(directoryPath, $".lexora_write_probe_{Guid.NewGuid():N}.tmp");
            using (var fs = new FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fs.WriteByte(0x01);
            }
            File.Delete(probePath);
            return Result<bool, AppError>.Success(true);
        }
        catch (UnauthorizedAccessException)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermWriteDenied));
        }
        catch (IOException)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermWriteDenied));
        }
    }

    public Result<bool, AppError> ValidateSqliteHeader(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.ValidationEmptyInput));
        }

        if (!File.Exists(filePath))
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoFileNotFound));
        }

        try
        {
            Span<byte> header = stackalloc byte[SqliteMagicHeader.Length];
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (fs.Length < SqliteMagicHeader.Length)
            {
                return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoInvalidSqliteHeader));
            }

            int totalRead = 0;
            while (totalRead < header.Length)
            {
                int read = fs.Read(header[totalRead..]);
                if (read == 0) break;
                totalRead += read;
            }

            if (totalRead < SqliteMagicHeader.Length || !header.SequenceEqual(SqliteMagicHeader))
            {
                return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoInvalidSqliteHeader));
            }

            return Result<bool, AppError>.Success(true);
        }
        catch (IOException)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.IoFileLocked));
        }
        catch (UnauthorizedAccessException)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.OsPermWriteDenied));
        }
    }

    public Result<string, AppError> ValidateOrderByColumn(
        string? requestedColumn,
        IReadOnlySet<string> allowedColumns,
        string defaultColumn)
    {
        ArgumentNullException.ThrowIfNull(allowedColumns);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultColumn);

        if (string.IsNullOrWhiteSpace(requestedColumn))
        {
            return Result<string, AppError>.Success(defaultColumn);
        }

        var trimmed = requestedColumn.Trim();
        var match = allowedColumns.FirstOrDefault(c => string.Equals(c, trimmed, StringComparison.OrdinalIgnoreCase));
        if (match == null)
        {
            return Result<string, AppError>.Failure(AppError.Create(
                ErrorCodes.ValidationInvalidFormat,
                details: new Dictionary<string, object?> { ["column"] = requestedColumn }));
        }

        return Result<string, AppError>.Success(match);
    }

    private static bool IsWithinBase(string fullTarget, string canonicalBase, string canonicalBaseWithSep)
    {
        return string.Equals(fullTarget, canonicalBase, StringComparison.OrdinalIgnoreCase)
               || fullTarget.StartsWith(canonicalBaseWithSep, StringComparison.OrdinalIgnoreCase);
    }
}
