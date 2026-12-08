using Microsoft.UI.Dispatching;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// Unified responsive layout breakpoints for Lexora's 3-tier adaptive system.
/// </summary>
public enum ResponsiveBreakpoint
{
    Compact,
    Medium,
    Expanded
}

/// <summary>
/// Centralized breakpoint thresholds and helpers synchronized across ShellPage and all 6 Hubs.
/// </summary>
public static class ResponsiveBreakpoints
{
    public const int WindowMinWidth = 720;
    public const int WindowMinHeight = 600;
    public const double MediumMinWidth = 900.0;
    public const double ExpandedMinWidth = 1280.0;

    public static ResponsiveBreakpoint Resolve(double width)
    {
        if (width >= ExpandedMinWidth)
        {
            return ResponsiveBreakpoint.Expanded;
        }

        if (width >= MediumMinWidth)
        {
            return ResponsiveBreakpoint.Medium;
        }

        return ResponsiveBreakpoint.Compact;
    }
}

/// <summary>
/// Coalesces rapid UI events (such as SizeChanged during window resize) using a DispatcherQueueTimer
/// to prevent layout cycles and resize storms. Must be disposed on Unloaded / Window.Closed.
/// </summary>
public sealed class DebouncedAction : IDisposable
{
    private readonly DispatcherQueueTimer _timer;
    private readonly Action _action;
    private bool _disposed;

    public DebouncedAction(DispatcherQueue dispatcherQueue, TimeSpan delay, Action action)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);
        ArgumentNullException.ThrowIfNull(action);

        _action = action;
        _timer = dispatcherQueue.CreateTimer();
        _timer.Interval = delay;
        _timer.IsRepeating = false;
        _timer.Tick += OnTimerTick;
    }

    public void Trigger()
    {
        if (_disposed)
        {
            return;
        }

        _timer.Stop();
        _timer.Start();
    }

    public void Cancel()
    {
        if (_disposed)
        {
            return;
        }

        _timer.Stop();
    }

    private void OnTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (_disposed)
        {
            return;
        }

        _action();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
    }
}
