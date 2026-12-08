using Lexora.Application.DTOs;
using Lexora.Application.DTOs.Learning;
using Lexora.Application.Interfaces;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.Views.Help;
using Lexora.Presentation.Views.Review;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace Lexora.Presentation.Views.Dashboard;

public sealed partial class DashboardPage : Page, ILocalizableView, IThemeAwareView, IScopedPage
{
    public DashboardViewModel ViewModel { get; }
    public object? ScopedViewModel => ViewModel;
    public ILocalizationService Loc { get; }
    private readonly ISoundFeedbackService _soundFeedback;
    private readonly INavigationService _navigationService;
    private readonly SizeChangedEventHandler _sizeChangedHandler;
    private readonly Windows.Foundation.TypedEventHandler<FrameworkElement, object> _themeChangedHandler;
    private DebouncedAction? _resizeDebounce;
    private CancellationTokenSource? _pageCts;

    public DashboardPage()
    {
        NavigationCacheMode = NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<DashboardViewModel>();
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _soundFeedback = App.Current.Services.GetRequiredService<ISoundFeedbackService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();

        _resizeDebounce = new DebouncedAction(
            DispatcherQueue,
            TimeSpan.FromMilliseconds(60),
            () => UpdateHeroMetricsLayout(ActualWidth));
        _sizeChangedHandler = (_, _) => _resizeDebounce?.Trigger();
        _themeChangedHandler = (_, _) => OnThemeChanged();

        InitializeComponent();

        Loaded += (_, _) =>
        {
            AttachPageHandlers();
            UpdateHeroMetricsLayout(ActualWidth);
        };
        Unloaded += (_, _) => DetachPageHandlers();
        AttachPageHandlers();
    }

    private void AttachPageHandlers()
    {
        SizeChanged -= _sizeChangedHandler;
        SizeChanged += _sizeChangedHandler;
        ActualThemeChanged -= _themeChangedHandler;
        ActualThemeChanged += _themeChangedHandler;
    }

    private void DetachPageHandlers()
    {
        SizeChanged -= _sizeChangedHandler;
        ActualThemeChanged -= _themeChangedHandler;
        _resizeDebounce?.Cancel();
        _resizeDebounce?.Dispose();
        _resizeDebounce = null;
    }

    private void UpdateHeroMetricsLayout(double width)
    {
        if (HeroMetricsGrid == null || HeroMetricsGrid.Children.Count < 4) return;

        bool isCompact = width > 0 && width < 900;
        if (isCompact && HeroMetricsGrid.ColumnDefinitions.Count != 2)
        {
            HeroMetricsGrid.ColumnDefinitions.Clear();
            HeroMetricsGrid.RowDefinitions.Clear();
            HeroMetricsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            HeroMetricsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            HeroMetricsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            HeroMetricsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < 4 && i < HeroMetricsGrid.Children.Count; i++)
            {
                if (HeroMetricsGrid.Children[i] is FrameworkElement child)
                {
                    Grid.SetRow(child, i / 2);
                    Grid.SetColumn(child, i % 2);
                }
            }
        }
        else if (!isCompact && HeroMetricsGrid.ColumnDefinitions.Count != 4)
        {
            HeroMetricsGrid.ColumnDefinitions.Clear();
            HeroMetricsGrid.RowDefinitions.Clear();
            for (int i = 0; i < 4; i++)
            {
                HeroMetricsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
            HeroMetricsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int i = 0; i < 4 && i < HeroMetricsGrid.Children.Count; i++)
            {
                if (HeroMetricsGrid.Children[i] is FrameworkElement child)
                {
                    Grid.SetRow(child, 0);
                    Grid.SetColumn(child, i);
                }
            }
        }
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            ViewModel.UpdateLanguageState();
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess) UpdateUI();
        else DispatcherQueue.TryEnqueue(UpdateUI);
    }

    public void OnThemeChanged()
    {
        void UpdateThemeUI()
        {
            ViewModel.RefreshVisuals();
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess) UpdateThemeUI();
        else DispatcherQueue.TryEnqueue(UpdateThemeUI);
    }

    private static bool _hasPlayedSessionBentoEntrance;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _pageCts?.Cancel();
        _pageCts?.Dispose();
        _pageCts = new CancellationTokenSource();

        try
        {
            // Yield once so ShellPage + MainWindow reveal frame completes smoothly before loading dashboard data
            await Task.Yield();
            await ViewModel.LoadDashboardAsync(_pageCts.Token);
            PlaySessionBentoEntrance();
        }
        catch (OperationCanceledException)
        {
            // Expected on navigation away
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DashboardPage] OnNavigatedTo error: {ex.Message}");
        }
    }

    private void PlaySessionBentoEntrance()
    {
        if (BentoMainGrid == null) return;
        var cards = new List<FrameworkElement>();
        foreach (var child in BentoMainGrid.Children)
        {
            if (child is Panel panel)
            {
                foreach (var inner in panel.Children)
                {
                    if (inner is FrameworkElement fe && fe.Visibility == Visibility.Visible)
                    {
                        cards.Add(fe);
                    }
                }
            }
        }
        Motion.CompositionMotion.AnimateStaggeredEntrance(cards, ref _hasPlayedSessionBentoEntrance);
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        _pageCts?.Cancel();
        _pageCts?.Dispose();
        _pageCts = null;
        DetachPageHandlers();
    }

    private async void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await ReloadDashboardAsync();
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        await ReloadDashboardAsync();
    }

    private async void ErrorState_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ReloadDashboardAsync();
    }

    private async Task ReloadDashboardAsync()
    {
        _pageCts?.Cancel();
        _pageCts?.Dispose();
        _pageCts = new CancellationTokenSource();
        await ViewModel.LoadDashboardAsync(_pageCts.Token);
    }

    private void EmptyState_ActionRequested(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        ViewModel.OpenVocabulary();
    }

    private void StartReviewButton_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        ViewModel.StartReviewSession();
    }

    private void StartPracticeButton_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        ViewModel.StartPracticeTest();
    }

    private void OpenLexiconButton_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        ViewModel.OpenVocabulary();
    }

    private void ReviewAtRiskWord_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        if (sender is FrameworkElement { Tag: AtRiskItemDto item })
        {
            ViewModel.ReviewAtRiskWord(item);
        }
    }

    private async void CompleteCurriculumTask_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        if (sender is FrameworkElement { Tag: CurriculumTaskDto task })
        {
            await ViewModel.CompleteCurriculumTaskAsync(task, _pageCts?.Token ?? CancellationToken.None);
        }
    }

    private async void OpenStudyPlanner_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        try
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var plannerService = App.GetScopeProviderFor(ViewModel).GetRequiredService<IStudyPlannerService>();
            var navService = App.Current.Services.GetService<INavigationService>();
            var dialog = new StudyPlannerDialog(plannerService, Loc, navService)
            {
                XamlRoot = xamlRoot
            };
            await dialog.ShowAsyncSafe(xamlRoot);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DashboardPage] OpenStudyPlanner error: {ex.Message}");
        }
    }

    private async void OpenListeningLab_Click(object sender, RoutedEventArgs e)
    {
        _soundFeedback.PlaySoftTapSound();
        try
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var labService = App.GetScopeProviderFor(ViewModel).GetRequiredService<IPronunciationListeningLabService>();
            var audioService = App.Current.Services.GetService<IAudioPlayerService>();
            var dialog = new ListeningLabDialog(labService, Loc, audioService)
            {
                XamlRoot = xamlRoot
            };
            await dialog.ShowAsyncSafe(xamlRoot);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DashboardPage] OpenListeningLab error: {ex.Message}");
        }
    }

    private void OpenFullGuide_Click(object sender, RoutedEventArgs e)
    {
        var tag = (sender as FrameworkElement)?.Tag?.ToString() ?? "GettingStarted";
        _navigationService.Navigate(typeof(HelpPage), tag);
    }
}
