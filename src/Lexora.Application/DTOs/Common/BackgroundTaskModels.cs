using Lexora.Domain.Common;

namespace Lexora.Application.DTOs.Common;

public enum BackgroundTaskState
{
    Running,
    Completed,
    Cancelled,
    Failed
}

public sealed record BackgroundTaskProgress(
    Guid TaskId,
    string TaskName,
    BackgroundTaskState State,
    double Percentage,
    string? StatusKey = null,
    AppError? Error = null);
