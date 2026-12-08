using Lexora.Application.DTOs.Learning;
using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces.Learning;

/// <summary>
/// Closed-Loop Learning Engine: captures mistakes across Practice, CAT, Listening Dictation,
/// Grammar, and Exam Simulation, promotes items to At-Risk, and routes them into
/// FSRS v5 Smart Review or Learning Storage atomically.
/// </summary>
public interface IClosedLoopService
{
    Task<Result<ClosedLoopOutcomeDto, AppError>> RecordMistakeAsync(
        LearningSignalInputDto input,
        CancellationToken cancellationToken = default);

    Task<Result<bool, AppError>> RecordCleanRecallAsync(
        Guid wordId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<AtRiskItemDto>, AppError>> GetAtRiskItemsAsync(
        int limit = 20,
        CancellationToken cancellationToken = default);
}
