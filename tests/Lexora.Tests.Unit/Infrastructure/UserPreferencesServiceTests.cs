using FluentAssertions;
using Lexora.Application.DTOs;
using Lexora.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lexora.Tests.Unit.Infrastructure;

public class UserPreferencesServiceTests : IDisposable
{
    private readonly string _tempDir;

    public UserPreferencesServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"lexora-prefs-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void LoadPreferences_WhenJsonCorrupted_ShouldBackupAndRestoreDefaults()
    {
        var settingsPath = Path.Combine(_tempDir, "settings.json");
        File.WriteAllText(settingsPath, "{ invalid json !!! ");

        var service = new UserPreferencesService(NullLogger<UserPreferencesService>.Instance, _tempDir);
        var prefs = service.GetPreferences();

        prefs.SchemaVersion.Should().Be(UserPreferences.CurrentSchemaVersion);
        prefs.LanguageCode.Should().Be("vi-VN");

        var backups = Directory.GetFiles(_tempDir, "settings.json.corrupted.*.bak");
        backups.Should().HaveCount(1);
        File.ReadAllText(backups[0]).Should().Contain("invalid json");

        // Restored settings.json should now be valid JSON
        var reloaded = new UserPreferencesService(NullLogger<UserPreferencesService>.Instance, _tempDir);
        reloaded.GetPreferences().SchemaVersion.Should().Be(UserPreferences.CurrentSchemaVersion);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, recursive: true); } catch { }
        }
    }
}
