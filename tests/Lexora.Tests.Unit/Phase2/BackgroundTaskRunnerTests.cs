using FluentAssertions;
using Lexora.Application.DTOs.Common;
using Lexora.Domain.Common;
using Lexora.Infrastructure.Services.Common;

namespace Lexora.Tests.Unit.Phase2;

public sealed class BackgroundTaskRunnerTests : IDisposable
{
    private readonly BackgroundTaskRunner _runner = new(maxConcurrency: 2);

    [Fact]
    public async Task RunAsync_WhenCancelledMidFlight_ReturnsCancelledAndCleansUpResources()
    {
        using var cts = new CancellationTokenSource();
        bool cleanedUp = false;
        var states = new List<BackgroundTaskState>();
        var progress = new Progress<BackgroundTaskProgress>(p => states.Add(p.State));

        var task = _runner.RunAsync<int>(
            "CancelableTestJob",
            async (_, ct) =>
            {
                try
                {
                    await Task.Delay(5000, ct);
                    return Result<int, AppError>.Success(1);
                }
                finally
                {
                    if (ct.IsCancellationRequested)
                        cleanedUp = true;
                }
            },
            progress,
            cts.Token);

        await Task.Delay(50);
        cts.Cancel();
        var result = await task;

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(ErrorCodes.InternalTaskCancelled);
        cleanedUp.Should().BeTrue();
        _runner.ActiveTaskCount.Should().Be(0);
    }

    [Fact]
    public async Task RunAsync_RespectsMaxConcurrencyBound()
    {
        int peakConcurrency = 0;
        int current = 0;

        var tasks = Enumerable.Range(0, 6).Select(i => _runner.RunAsync<int>(
            $"Job_{i}",
            async (_, ct) =>
            {
                int now = Interlocked.Increment(ref current);
                int snapshot;
                do
                {
                    snapshot = Volatile.Read(ref peakConcurrency);
                    if (now <= snapshot) break;
                } while (Interlocked.CompareExchange(ref peakConcurrency, now, snapshot) != snapshot);

                await Task.Delay(40, ct);
                Interlocked.Decrement(ref current);
                return Result<int, AppError>.Success(i);
            }));

        var results = await Task.WhenAll(tasks);

        results.Should().OnlyContain(r => r.IsSuccess);
        peakConcurrency.Should().BeLessThanOrEqualTo(2);
        _runner.ActiveTaskCount.Should().Be(0);
    }

    public void Dispose() => _runner.Dispose();
}
