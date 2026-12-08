using FluentAssertions;
using Lexora.Infrastructure.Logging;
using Microsoft.Extensions.Logging;

namespace Lexora.Tests.Unit.Infrastructure;

public class RollingFileLoggerProviderTests : IDisposable
{
    private readonly string _logDir;

    public RollingFileLoggerProviderTests()
    {
        _logDir = Path.Combine(Path.GetTempPath(), $"lexora-log-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_logDir);
    }

    [Fact]
    public void Logger_ShouldIncludeCorrelationId_AndRedactSensitiveData()
    {
        using (var provider = new RollingFileLoggerProvider(_logDir, LogLevel.Information))
        {
            var logger = provider.CreateLogger("TestCategory");
            using (CorrelationContext.BeginScope("abc12345"))
            {
                logger.LogInformation("User user@example.com authenticated with token=secret_xyz_999");
            }
        }

        var logFiles = Directory.GetFiles(_logDir, "lexora-*.log");
        logFiles.Should().HaveCount(1);

        var content = File.ReadAllText(logFiles[0]);
        content.Should().Contain("[cid:abc12345]");
        content.Should().Contain("***@***.***");
        content.Should().Contain("token=***REDACTED***");
        content.Should().NotContain("user@example.com");
        content.Should().NotContain("secret_xyz_999");
    }

    public void Dispose()
    {
        if (Directory.Exists(_logDir))
        {
            try { Directory.Delete(_logDir, recursive: true); } catch { }
        }
    }
}
