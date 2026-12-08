namespace Lexora.Domain.Common;

/// <summary>
/// Standardized application error codes for Lexora v2.0 (1 Source of Truth).
/// Core/Application/Infrastructure MUST return ErrorCodes without hardcoded user-facing prose;
/// Presentation maps each code 1-to-1 to LocalizationService (vi-VN / en-US).
/// </summary>
public static class ErrorCodes
{
    // Phase 1 aliases (preserved for backward compatibility)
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

    // Phase 2 standardized ErrorCodes
    // IO_*
    public const string IoFileNotFound = "IO_FILE_NOT_FOUND";
    public const string IoFileLocked = "IO_FILE_LOCKED";
    public const string IoPayloadTooLarge = "IO_PAYLOAD_TOO_LARGE";
    public const string IoInvalidFormat = "IO_INVALID_FORMAT";
    public const string IoInvalidSqliteHeader = "IO_INVALID_SQLITE_HEADER";
    public const string IoPathTraversalBlocked = "IO_PATH_TRAVERSAL_BLOCKED";

    // OS_PERM_*
    public const string OsPermWriteDenied = "OS_PERM_WRITE_DENIED";
    public const string OsPermDpapiFailed = "OS_PERM_DPAPI_FAILED";

    // DB_* & CONFLICT_*
    public const string DbConnectionFailed = "DB_CONNECTION_FAILED";
    public const string DbLockTimeout = "DB_LOCK_TIMEOUT";
    public const string DbConstraintViolation = "DB_CONSTRAINT_VIOLATION";
    public const string ConflictVersionMismatch = "CONFLICT_VERSION_MISMATCH";

    // VALIDATION_*
    public const string ValidationEmptyInput = "VALIDATION_EMPTY_INPUT";
    public const string ValidationDuplicateEntry = "VALIDATION_DUPLICATE_ENTRY";
    public const string ValidationInvalidFormat = "VALIDATION_INVALID_FORMAT";

    // SRS_*
    public const string SrsInvalidRatingCode = "SRS_INVALID_RATING";
    public const string SrsCardNotFoundCode = "SRS_CARD_NOT_FOUND";

    // EXAM_*
    public const string ExamNoQuestionsAvailable = "EXAM_NO_QUESTIONS_AVAILABLE";
    public const string ExamSessionNotFound = "EXAM_SESSION_NOT_FOUND";
    public const string ExamCheckpointCorrupted = "EXAM_CHECKPOINT_CORRUPTED";

    // AUDIO_*
    public const string AudioTtsUnavailableCode = "AUDIO_TTS_UNAVAILABLE";
    public const string AudioInvalidLoopRange = "AUDIO_INVALID_LOOP_RANGE";
    public const string AudioCacheFailed = "AUDIO_CACHE_FAILED";

    // UPDATE_*
    public const string UpdateNetworkOffline = "UPDATE_NETWORK_OFFLINE";
    public const string UpdateCheckFailed = "UPDATE_CHECK_FAILED";

    // INTERNAL_*
    public const string InternalUnexpectedError = "INTERNAL_UNEXPECTED_ERROR";
    public const string InternalTaskCancelled = "INTERNAL_TASK_CANCELLED";
}

/// <summary>
/// Structured, localizable error payload (ADR-0006 + Phase 2).
/// </summary>
public sealed record AppError(
    string Code,
    string LocalizationKey,
    string? Detail = null,
    bool IsRecoverable = true,
    string? CorrelationId = null,
    IReadOnlyDictionary<string, object?>? Details = null)
{
    public static AppError Create(
        string code,
        string? correlationId = null,
        IReadOnlyDictionary<string, object?>? details = null,
        bool isRecoverable = true)
        => new(code, code, null, isRecoverable, correlationId, details);
}
