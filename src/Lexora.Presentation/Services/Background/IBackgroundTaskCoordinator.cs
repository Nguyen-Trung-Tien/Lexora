using Lexora.Application.DTOs.Common;
using Lexora.Domain.Common;

namespace Lexora.Presentation.Services;

/// <summary>
/// Presentation-layer coordinator bridging <see cref="Lexora.Application.Interfaces.Common.IBackgroundTaskRunner"/>
/// with the global Shell <c>ProgressBanner</c> and user-initiated cancellation.
/// </summary>
public interface IBackgroundTaskCoordinator
{
    BackgroundTaskProgress? CurrentProgress { get; }
    event EventHandler<BackgroundTaskProgress?>? ProgressUpdated;

    Task<Result<T, AppError>> RunTrackedAsync<T>(
        string taskName,
        Func<IProgress<BackgroundTaskProgress>, CancellationToken, Task<Result<T, AppError>>> work,
        CancellationToken externalToken = default);

    void CancelActiveTask();
}
