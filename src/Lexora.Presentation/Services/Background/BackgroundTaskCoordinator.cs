using Lexora.Application.DTOs.Common;
using Lexora.Application.Interfaces.Common;
using Lexora.Domain.Common;

namespace Lexora.Presentation.Services;

public sealed class BackgroundTaskCoordinator(IBackgroundTaskRunner taskRunner) : IBackgroundTaskCoordinator
{
    private readonly IBackgroundTaskRunner _taskRunner = taskRunner
        ?? throw new ArgumentNullException(nameof(taskRunner));

    private CancellationTokenSource? _activeCts;
    private readonly object _gate = new();

    public BackgroundTaskProgress? CurrentProgress { get; private set; }
    public event EventHandler<BackgroundTaskProgress?>? ProgressUpdated;

    public async Task<Result<T, AppError>> RunTrackedAsync<T>(
        string taskName,
        Func<IProgress<BackgroundTaskProgress>, CancellationToken, Task<Result<T, AppError>>> work,
        CancellationToken externalToken = default)
    {
        CancellationTokenSource linkedCts;
        lock (_gate)
        {
            _activeCts?.Cancel();
            _activeCts?.Dispose();
            _activeCts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
            linkedCts = _activeCts;
        }

        var progress = new Progress<BackgroundTaskProgress>(p =>
        {
            CurrentProgress = p;
            ProgressUpdated?.Invoke(this, p);
        });

        try
        {
            return await _taskRunner.RunAsync(taskName, work, progress, linkedCts.Token).ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                if (ReferenceEquals(_activeCts, linkedCts))
                {
                    _activeCts = null;
                }
            }
            linkedCts.Dispose();
        }
    }

    public void CancelActiveTask()
    {
        lock (_gate)
        {
            _activeCts?.Cancel();
        }
    }
}
