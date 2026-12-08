using Lexora.Application.DTOs.Test;
using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces.Test;

/// <summary>
/// Manages timed TOEIC/VSTEP/IELTS exam simulations with atomic crash-recovery checkpoints
/// and topic/CEFR weakness analytics connected to the Closed-Loop Engine.
/// </summary>
public interface IExamSimulationService
{
    Task<Result<ExamSimulationSessionDto, AppError>> StartExamAsync(
        ExamSimulationConfigDto config,
        CancellationToken cancellationToken = default);

    Task<Result<bool, AppError>> SaveCheckpointAsync(
        ExamCheckpointDto checkpoint,
        CancellationToken cancellationToken = default);

    Task<Result<ExamCheckpointDto?, AppError>> TryRecoverLatestCheckpointAsync(
        CancellationToken cancellationToken = default);

    Task<Result<ExamSimulationResultDto, AppError>> CompleteExamAsync(
        ExamCheckpointDto finalState,
        int totalDurationSeconds,
        CancellationToken cancellationToken = default);

    Task<Result<bool, AppError>> DiscardCheckpointAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);
}
