using Lexora.Application.DTOs.Common;
using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces.Common;

/// <summary>
/// Asynchronous background task engine with SemaphoreSlim concurrency throttling,
/// structured progress reporting, and guaranteed CancellationToken cleanup.
/// </summary>
public interface IBackgroundTaskRunner
{
    int ActiveTaskCount { get; }

    /// <summary>
    /// Cancels all in-flight background tasks (used during graceful application shutdown).
    /// </summary>
    void CancelAll();

    Task<Result<T, AppError>> RunAsync<T>(
        string taskName,
        Func<IProgress<BackgroundTaskProgress>, CancellationToken, Task<Result<T, AppError>>> work,
        IProgress<BackgroundTaskProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
