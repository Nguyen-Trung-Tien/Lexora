using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces.Security;

/// <summary>
/// OS-backed encrypted secret storage (Windows DPAPI CurrentUser scope).
/// Never stores plaintext secrets in JSON, SQLite, or user settings.
/// </summary>
public interface ISecretStore
{
    Task<Result<bool, AppError>> SetSecretAsync(string key, string value, CancellationToken cancellationToken = default);
    Task<Result<string?, AppError>> GetSecretAsync(string key, CancellationToken cancellationToken = default);
    Task<Result<bool, AppError>> DeleteSecretAsync(string key, CancellationToken cancellationToken = default);
}
