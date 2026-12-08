using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces.Security;

/// <summary>
/// Centralized filesystem security guard enforcing canonical path containment,
/// import payload ceilings, write permissions, SQLite header validation, and ORDER BY whitelists.
/// </summary>
public interface IFileSystemGuard
{
    Result<string, AppError> ResolveSafePath(string baseDirectory, string targetPath);
    Result<bool, AppError> ValidateImportFileSize(string filePath, long maxBytes = 20L * 1024 * 1024);
    Result<bool, AppError> ValidateDirectoryWriteAccess(string directoryPath);
    Result<bool, AppError> ValidateSqliteHeader(string filePath);
    Result<string, AppError> ValidateOrderByColumn(
        string? requestedColumn,
        IReadOnlySet<string> allowedColumns,
        string defaultColumn);
}
