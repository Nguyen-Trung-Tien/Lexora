namespace Lexora.Domain.Common;

/// <summary>
/// Standardized application error codes for Lexora v2.0 (ADR-0006).
/// </summary>
public static class ErrorCodes
{
    public const string DbLocked = "LEX_DB_LOCKED";
    public const string DbMigrationFailed = "LEX_DB_MIGRATION_FAILED";
    public const string DbBackupInvalid = "LEX_DB_BACKUP_INVALID";
    public const string IoPathBlocked = "LEX_IO_PATH_BLOCKED";
    public const string IoImportTooLarge = "LEX_IO_IMPORT_TOO_LARGE";
    public const string IoConfigCorrupted = "LEX_IO_CONFIG_CORRUPTED";
    public const string SrsInvalidRating = "LEX_SRS_INVALID_RATING";
    public const string SrsCardNotFound = "LEX_SRS_CARD_NOT_FOUND";
    public const string AudioTtsUnavailable = "LEX_AUDIO_TTS_UNAVAILABLE";
    public const string NetOffline = "LEX_NET_OFFLINE";
}

/// <summary>
/// Structured, localizable error payload (ADR-0006).
/// </summary>
public sealed record AppError(
    string Code,
    string LocalizationKey,
    string? Detail = null,
    bool IsRecoverable = true);
