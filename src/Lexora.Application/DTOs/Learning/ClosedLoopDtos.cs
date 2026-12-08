namespace Lexora.Application.DTOs.Learning;

public sealed record LearningSignalInputDto(
    string SourceModule,
    string TargetEntityType,
    Guid TargetEntityId,
    int Severity = 1,
    string? ReasonCode = null,
    double? DictationScorePercent = null,
    bool EnqueueToSmartReview = true,
    bool EnqueueToLearningStorage = false);

public sealed record ClosedLoopOutcomeDto(
    Guid SignalId,
    Guid TargetEntityId,
    bool IsAtRisk,
    bool QueuedForSmartReview,
    bool AddedToLearningStorage,
    int RecentErrorCount7Days);

public sealed record AtRiskItemDto(
    Guid WordId,
    Guid ReviewCardId,
    string Term,
    string? Phonetic,
    int Lapses,
    bool IsLeech,
    int ConsecutiveCleanRecalls,
    DateTime NextReviewAtUtc,
    string? PrimaryMeaning = null);
