using Lexora.Application.DTOs.Common;
using Lexora.Application.Interfaces.Common;
using Lexora.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lexora.Infrastructure.Services.Common;

/// <summary>
/// Executes heavy I/O, DB, Audio, and Update tasks off the UI thread with
/// bounded concurrency (<see cref="SemaphoreSlim"/>), progress reporting, and
/// clean cancellation semantics.
/// </summary>
public sealed class BackgroundTaskRunner : IBackgroundTaskRunner, IDisposable
{
    private readonly SemaphoreSlim _concurrencyGate;
    private readonly ILogger<BackgroundTaskRunner> _logger;
    private readonly CancellationTokenSource _shutdownCts = new();
    private int _activeTaskCount;
    private bool _disposed;

    public BackgroundTaskRunner(int maxConcurrency = 3, ILogger<BackgroundTaskRunner>? logger = null)
    {
        if (maxConcurrency <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxConcurrency), "Max concurrency must be >= 1.");

        _concurrencyGate = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        _logger = logger ?? NullLogger<BackgroundTaskRunner>.Instance;
    }

    public int ActiveTaskCount => Volatile.Read(ref _activeTaskCount);

    public void CancelAll()
    {
        if (_disposed) return;
        try { _shutdownCts.Cancel(); } catch (ObjectDisposedException) { }
    }

    public async Task<Result<T, AppError>> RunAsync<T>(
        string taskName,
        Func<IProgress<BackgroundTaskProgress>, CancellationToken, Task<Result<T, AppError>>> work,
        IProgress<BackgroundTaskProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(taskName);
        ArgumentNullException.ThrowIfNull(work);

        var taskId = Guid.NewGuid();
        var correlationId = taskId.ToString("N")[..12];

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdownCts.Token);
        var effectiveToken = linkedCts.Token;

        try
        {
            await _concurrencyGate.WaitAsync(effectiveToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            var cancelError = AppError.Create(ErrorCodes.InternalTaskCancelled, correlationId);
            progress?.Report(new BackgroundTaskProgress(taskId, taskName, BackgroundTaskState.Cancelled, 0, Error: cancelError));
            return Result<T, AppError>.Failure(cancelError);
        }

        Interlocked.Increment(ref _activeTaskCount);
        progress?.Report(new BackgroundTaskProgress(taskId, taskName, BackgroundTaskState.Running, 0));

        try
        {
            effectiveToken.ThrowIfCancellationRequested();

            var innerProgress = new Progress<BackgroundTaskProgress>(p =>
            {
                progress?.Report(p with { TaskId = taskId, TaskName = taskName });
            });

            var result = await Task.Run(() => work(innerProgress, effectiveToken), effectiveToken).ConfigureAwait(false);

            if (result.IsSuccess)
            {
                progress?.Report(new BackgroundTaskProgress(taskId, taskName, BackgroundTaskState.Completed, 100));
            }
            else
            {
                progress?.Report(new BackgroundTaskProgress(taskId, taskName, BackgroundTaskState.Failed, 100, Error: result.Error));
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Background task {TaskName} ({CorrelationId}) was cancelled.", taskName, correlationId);
            var cancelError = AppError.Create(ErrorCodes.InternalTaskCancelled, correlationId);
            progress?.Report(new BackgroundTaskProgress(taskId, taskName, BackgroundTaskState.Cancelled, 0, Error: cancelError));
            return Result<T, AppError>.Failure(cancelError);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Background task {TaskName} ({CorrelationId}) failed unexpectedly.", taskName, correlationId);
            var error = AppError.Create(
                ErrorCodes.InternalUnexpectedError,
                correlationId,
                new Dictionary<string, object?> { ["exceptionType"] = ex.GetType().Name });
            progress?.Report(new BackgroundTaskProgress(taskId, taskName, BackgroundTaskState.Failed, 100, Error: error));
            return Result<T, AppError>.Failure(error);
        }
        finally
        {
            Interlocked.Decrement(ref _activeTaskCount);
            _concurrencyGate.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _shutdownCts.Cancel(); } catch (ObjectDisposedException) { }
        _shutdownCts.Dispose();
        _concurrencyGate.Dispose();
    }
}
