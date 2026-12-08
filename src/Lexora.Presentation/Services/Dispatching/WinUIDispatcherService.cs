using Microsoft.UI.Dispatching;

namespace Lexora.Presentation.Services;

/// <summary>
/// WinUI 3 DispatcherQueue-backed implementation of <see cref="IDispatcherService"/>.
/// </summary>
public sealed class WinUIDispatcherService : IDispatcherService
{
    private readonly DispatcherQueue? _dispatcherQueue;

    public WinUIDispatcherService(DispatcherQueue? dispatcherQueue = null)
    {
        _dispatcherQueue = dispatcherQueue;
    }

    public async Task EnsureOnUIThreadAsync()
    {
        var dq = _dispatcherQueue
            ?? DispatcherQueue.GetForCurrentThread()
            ?? App.Current?.UIDispatcherQueue
            ?? App.Current?.MainWindow?.DispatcherQueue;

        await dq.EnsureOnUIThreadAsync();
    }
}
