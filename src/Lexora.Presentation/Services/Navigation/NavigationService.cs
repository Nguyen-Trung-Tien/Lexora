using Lexora.Presentation.Views.Dashboard;
using Lexora.Presentation.Views.Grammar;
using Lexora.Presentation.Views.Help;
using Lexora.Presentation.Views.Lexicon;
using Lexora.Presentation.Views.PracticeArena;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Roadmap;
using Lexora.Presentation.Views.Settings;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace Lexora.Presentation.Services;

public class NavigationService : INavigationService
{
    private sealed record NavigationRequest(Type PageType, object? Parameter, NavigationTransitionInfo? TransitionInfo, bool Force);

    private Frame? _frame;
    private Type? _currentTargetPageType;
    private bool _isNavigating;
    private NavigationRequest? _pendingRequest;
    private WeakReference<Page>? _outgoingPageRef;

    public event EventHandler<Type>? Navigated;

    public Type? CurrentPageType => _currentTargetPageType ?? _frame?.CurrentSourcePageType ?? _frame?.Content?.GetType();
    public bool HasPendingNavigation => _pendingRequest != null;
    public bool IsNavigating => _isNavigating;

    private readonly Microsoft.UI.Xaml.Navigation.NavigatingCancelEventHandler _navigatingHandler;
    private readonly Microsoft.UI.Xaml.Navigation.NavigatedEventHandler _navigatedHandler;
    private readonly Microsoft.UI.Xaml.Navigation.NavigationFailedEventHandler _navigationFailedHandler;
    private readonly Microsoft.UI.Xaml.Navigation.NavigationStoppedEventHandler _navigationStoppedHandler;

    public NavigationService()
    {
        _navigatingHandler = (s, e) =>
        {
            if (_frame?.Content is Page outgoingPage)
            {
                _outgoingPageRef = new WeakReference<Page>(outgoingPage);
            }
        };

        _navigatedHandler = (s, e) =>
        {
            _isNavigating = false;
            if (e.SourcePageType != null)
            {
                _currentTargetPageType = e.SourcePageType;
                Navigated?.Invoke(this, e.SourcePageType);
            }

            if (_outgoingPageRef != null &&
                _outgoingPageRef.TryGetTarget(out var outgoingPage) &&
                !ReferenceEquals(outgoingPage, e.Content) &&
                outgoingPage.NavigationCacheMode == Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Disabled)
            {
                _outgoingPageRef = null;
                App.ReleaseScopeForPage(outgoingPage);
            }
            else
            {
                _outgoingPageRef = null;
            }

            ProcessPendingNavigation();
        };

        _navigationFailedHandler = (s, e) =>
        {
            e.Handled = true;
            _isNavigating = false;
            _currentTargetPageType = _frame?.CurrentSourcePageType ?? _frame?.Content?.GetType();
            System.Diagnostics.Debug.WriteLine($"[NavigationService] Frame.NavigationFailed: {e.SourcePageType} -> {e.Exception}");
            App.LogCrash($"NavigationService.NavigationFailed({e.SourcePageType?.Name})", e.Exception);
            ProcessPendingNavigation();
        };

        _navigationStoppedHandler = (s, e) =>
        {
            _isNavigating = false;
            ProcessPendingNavigation();
        };
    }

    public void Initialize(Frame frame)
    {
        if (_frame != null)
        {
            _frame.Navigating -= _navigatingHandler;
            _frame.Navigated -= _navigatedHandler;
            _frame.NavigationFailed -= _navigationFailedHandler;
            _frame.NavigationStopped -= _navigationStoppedHandler;
        }

        _frame = frame;
        _frame.Navigating += _navigatingHandler;
        _frame.Navigated += _navigatedHandler;
        _frame.NavigationFailed += _navigationFailedHandler;
        _frame.NavigationStopped += _navigationStoppedHandler;
    }

    public bool Navigate(Type pageType, object? parameter = null, NavigationTransitionInfo? transitionInfo = null, bool force = false)
    {
        if (_frame == null)
        {
            System.Diagnostics.Debug.WriteLine($"[NavigationService] Cannot navigate to {pageType.Name}: _frame has not been initialized.");
            return false;
        }

        if (_frame.DispatcherQueue != null && !_frame.DispatcherQueue.HasThreadAccess)
        {
            return _frame.DispatcherQueue.TryEnqueue(() =>
            {
                Navigate(pageType, parameter, transitionInfo, force);
            });
        }

        // Avoid redundant navigation to current active/target page if parameter hasn't changed
        if (!force && parameter == null && CurrentPageType == pageType)
        {
            return false;
        }

        // If already on target Hub page and we have a HubNavigationParameter, apply it in-place without recreating the Page
        if (!force && CurrentPageType == pageType && parameter is HubNavigationParameter hubParam && _frame.Content is IHubNavigable hubNavigable)
        {
            hubNavigable.ApplyHubNavigation(hubParam);
            return true;
        }

        // If a navigation is currently in-flight, coalesce/queue this request instead of re-entering Frame.Navigate
        if (_isNavigating)
        {
            _currentTargetPageType = pageType;
            _pendingRequest = new NavigationRequest(pageType, parameter, transitionInfo, force);
            return true;
        }

        try
        {
            _isNavigating = true;
            _currentTargetPageType = pageType;
            transitionInfo ??= new SuppressNavigationTransitionInfo();
            bool result = _frame.Navigate(pageType, parameter, transitionInfo);
            if (!result)
            {
                _isNavigating = false;
                _currentTargetPageType = _frame.CurrentSourcePageType ?? _frame.Content?.GetType();
            }
            return result;
        }
        catch (Exception ex)
        {
            _isNavigating = false;
            _currentTargetPageType = _frame.CurrentSourcePageType ?? _frame.Content?.GetType();
            System.Diagnostics.Debug.WriteLine($"[NavigationService] Navigation failed to {pageType.Name}: {ex}");
            App.LogCrash($"NavigationService.Navigate({pageType.Name})", ex);
            ProcessPendingNavigation();
            return false;
        }
    }

    public bool NavigateTo(string hubRoute, string? subTab = null, object? parameter = null, NavigationTransitionInfo? transitionInfo = null, bool force = false)
    {
        var pageType = ResolveHubPageType(hubRoute);
        if (pageType == null)
        {
            System.Diagnostics.Debug.WriteLine($"[NavigationService] Unknown hub route: {hubRoute}");
            return false;
        }

        if (string.Equals(hubRoute, HubRoutes.Review, StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(subTab))
        {
            subTab = PracticeSubTabs.Review;
        }

        object? navParam = (!string.IsNullOrWhiteSpace(subTab) || parameter != null)
            ? new HubNavigationParameter(subTab, parameter)
            : null;

        // If navigating to a single-page Hub with a direct payload (no subTab), pass payload directly when page doesn't implement IHubNavigable
        if (string.IsNullOrWhiteSpace(subTab) && parameter != null && !typeof(IHubNavigable).IsAssignableFrom(pageType))
        {
            navParam = parameter;
        }

        return Navigate(pageType, navParam, transitionInfo, force);
    }

    private static Type? ResolveHubPageType(string hubRoute) => hubRoute switch
    {
        HubRoutes.CommandCenter or "Dashboard" => typeof(DashboardPage),
        HubRoutes.Lexicon or "KnowledgeStudio" => typeof(LexiconWorkspacePage),
        HubRoutes.Review => typeof(PracticeArenaPage),
        HubRoutes.Practice or "PracticeArena" => typeof(PracticeArenaPage),
        HubRoutes.Grammar => typeof(GrammarWorkspacePage),
        HubRoutes.RoadmapSystem or "Roadmap" => typeof(RoadmapPage),
        HubRoutes.Settings => typeof(SettingsPage),
        HubRoutes.Help => typeof(HelpPage),
        _ => null
    };

    private void ProcessPendingNavigation()
    {
        if (_pendingRequest == null) return;

        var req = _pendingRequest;
        _pendingRequest = null;

        if (_frame?.DispatcherQueue != null)
        {
            _frame.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Normal, () =>
            {
                Navigate(req.PageType, req.Parameter, req.TransitionInfo, req.Force);
            });
        }
        else
        {
            Navigate(req.PageType, req.Parameter, req.TransitionInfo, req.Force);
        }
    }

    public void Reload(NavigationTransitionInfo? transitionInfo = null)
    {
        if (_frame?.Content is Page currentPage)
        {
            Navigate(currentPage.GetType(), force: true, transitionInfo: transitionInfo ?? new SuppressNavigationTransitionInfo());
        }
    }

    public bool CanGoBack => _frame?.CanGoBack ?? false;

    public void GoBack()
    {
        try
        {
            if (CanGoBack)
            {
                _frame?.GoBack();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NavigationService] GoBack failed: {ex.Message}");
        }
    }
}
