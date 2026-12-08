using System.Text;
using FluentAssertions;
using Lexora.Domain.Common;
using Lexora.Infrastructure.Services.Security;

namespace Lexora.Tests.Unit.Phase2;

public sealed class FileSystemGuardTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly FileSystemGuard _guard = new();

    public FileSystemGuardTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"lexora_guard_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    [Theory]
    [InlineData("../secret.db")]
    [InlineData("..\\..\\Windows\\System32\\drivers\\etc\\hosts")]
    [InlineData("sub/../../escape.txt")]
    [InlineData("C:\\Windows\\win.ini")]
    public void ResolveSafePath_WhenPathTraversalAttempted_ReturnsIoPathTraversalBlocked(string maliciousPath)
    {
        var result = _guard.ResolveSafePath(_tempRoot, maliciousPath);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.IoPathTraversalBlocked);
    }

    [Fact]
    public void ResolveSafePath_WhenPathIsWithinBase_ReturnsCanonicalPath()
    {
        var result = _guard.ResolveSafePath(_tempRoot, Path.Combine("audio", "hello_uk.wav"));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().StartWith(Path.GetFullPath(_tempRoot));
    }

    [Fact]
    public void ValidateImportFileSize_WhenFileExceedsLimit_ReturnsIoPayloadTooLarge()
    {
        var filePath = Path.Combine(_tempRoot, "large.csv");
        File.WriteAllBytes(filePath, new byte[1024]);

        var result = _guard.ValidateImportFileSize(filePath, maxBytes: 512);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.IoPayloadTooLarge);
    }

    [Fact]
    public void ValidateSqliteHeader_WhenValidHeader_ReturnsSuccess()
    {
        var dbPath = Path.Combine(_tempRoot, "valid.db");
        var header = "SQLite format 3\0"u8.ToArray();
        File.WriteAllBytes(dbPath, header.Concat(new byte[32]).ToArray());

        var result = _guard.ValidateSqliteHeader(dbPath);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void ValidateSqliteHeader_WhenInvalidHeader_ReturnsIoInvalidSqliteHeader()
    {
        var badPath = Path.Combine(_tempRoot, "bad.db");
        File.WriteAllText(badPath, "NOT_A_SQLITE_FILE", Encoding.UTF8);

        var result = _guard.ValidateSqliteHeader(badPath);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.IoInvalidSqliteHeader);
    }

    [Fact]
    public void ValidateOrderByColumn_WhenNotWhitelisted_ReturnsValidationInvalidFormat()
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Term", "CreatedAtUtc", "CefrLevel" };

        var invalid = _guard.ValidateOrderByColumn("Term; DROP TABLE Words;--", allowed, "Term");
        invalid.IsFailure.Should().BeTrue();
        invalid.Error.Code.Should().Be(ErrorCodes.ValidationInvalidFormat);

        var valid = _guard.ValidateOrderByColumn("cefrlevel", allowed, "Term");
        valid.IsSuccess.Should().BeTrue();
        valid.Value.Should().Be("CefrLevel");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
        }
        catch { }
    }
}
