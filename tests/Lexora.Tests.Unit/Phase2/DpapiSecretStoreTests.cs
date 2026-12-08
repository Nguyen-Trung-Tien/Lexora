using System.Text;
using FluentAssertions;
using Lexora.Infrastructure.Services.Security;

namespace Lexora.Tests.Unit.Phase2;

public sealed class DpapiSecretStoreTests : IDisposable
{
    private readonly string _tempSecretsDir;
    private readonly DpapiSecretStore _store;

    public DpapiSecretStoreTests()
    {
        _tempSecretsDir = Path.Combine(Path.GetTempPath(), $"lexora_dpapi_test_{Guid.NewGuid():N}");
        _store = new DpapiSecretStore(new FileSystemGuard(), _tempSecretsDir);
    }

    [Fact]
    public async Task SetAndGetSecretAsync_OnWindows_EncryptsOnDiskAndRoundTripsPlaintext()
    {
        if (!OperatingSystem.IsWindows()) return;

        const string key = "github_pat_sync";
        const string secret = "ghp_super_secret_token_12345";

        var setResult = await _store.SetSecretAsync(key, secret);
        setResult.IsSuccess.Should().BeTrue();

        var files = Directory.GetFiles(_tempSecretsDir, "*.dpapi");
        files.Should().HaveCount(1);
        var rawDiskText = await File.ReadAllTextAsync(files[0], Encoding.UTF8);
        rawDiskText.Should().NotContain(secret);

        var getResult = await _store.GetSecretAsync(key);
        getResult.IsSuccess.Should().BeTrue();
        getResult.Value.Should().Be(secret);

        var deleteResult = await _store.DeleteSecretAsync(key);
        deleteResult.IsSuccess.Should().BeTrue();

        var afterDelete = await _store.GetSecretAsync(key);
        afterDelete.IsSuccess.Should().BeTrue();
        afterDelete.Value.Should().BeNull();
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempSecretsDir))
                Directory.Delete(_tempSecretsDir, recursive: true);
        }
        catch { }
    }
}
