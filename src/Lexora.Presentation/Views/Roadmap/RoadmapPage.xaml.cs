using Lexora.Application.DTOs;
using Lexora.Domain.Enums;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Lexora.Presentation.Views.Roadmap;

public sealed partial class RoadmapPage : Page, ILocalizableView, IThemeAwareView
{
    public RoadmapViewModel ViewModel { get; }
    public Lexora.Presentation.Services.ILocalizationService Loc { get; }
    private readonly System.ComponentModel.PropertyChangedEventHandler _propChangedHandler;
    private DebouncedAction? _resizeDebounce;

    public RoadmapPage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<RoadmapViewModel>();
        Loc = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.ILocalizationService>();
        DataContext = ViewModel;

        InitializeComponent();

        _propChangedHandler = (s, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.ActiveRoadmap)
                || e.PropertyName == nameof(ViewModel.HasActiveRoadmap)
                || e.PropertyName == nameof(ViewModel.SelectedViewMode))
            {
                DispatcherQueue?.TryEnqueue(() =>
                {
                    Bindings.Update();
                    UpdateTabButtonsState();
                    RenderMilestoneTrack();
                });
            }
            else if (e.PropertyName == nameof(ViewModel.SelectedNode))
            {
                DispatcherQueue?.TryEnqueue(() =>
                {
                    Bindings.Update();
                    RenderMilestoneTrack();
                });
            }
            else if (e.PropertyName == nameof(ViewModel.StatusMessage))
            {
                DispatcherQueue?.TryEnqueue(() =>
                {
                    if (StatusInfoBar != null)
                    {
                        var msg = ViewModel.StatusMessage;
                        StatusInfoBar.IsOpen = !string.IsNullOrWhiteSpace(msg);
                        StatusInfoBar.Severity = (!string.IsNullOrWhiteSpace(msg) &&
                            (msg.Contains("error", StringComparison.OrdinalIgnoreCase)
                             || msg.Contains("lỗi", StringComparison.OrdinalIgnoreCase)
                             || msg.Contains("fail", StringComparison.OrdinalIgnoreCase)
                             || msg.Contains("exception", StringComparison.OrdinalIgnoreCase)))
                            ? InfoBarSeverity.Error
                            : InfoBarSeverity.Informational;
                    }
                });
            }
        };
        ViewModel.PropertyChanged += _propChangedHandler;

        Loaded += Page_Loaded;
        Unloaded += Page_Unloaded;
        SizeChanged += Page_SizeChanged;
        ActualThemeChanged += Page_ActualThemeChanged;
    }

    private void Page_ActualThemeChanged(FrameworkElement sender, object args) => OnThemeChanged();

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        SizeChanged -= Page_SizeChanged;
        ActualThemeChanged -= Page_ActualThemeChanged;
        _resizeDebounce?.Cancel();
        _resizeDebounce?.Dispose();
        _resizeDebounce = null;
    }

    private void StatusInfoBar_Closed(InfoBar sender, InfoBarClosedEventArgs args)
    {
        ViewModel.StatusMessage = string.Empty;
    }

    public void OnLanguageChanged()
    {
        Bindings.Update();
        UpdateTabButtonsState();
    }

    public void OnThemeChanged()
    {
        UpdateTabButtonsState();
        RenderMilestoneTrack();
    }

    protected override async void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        try
        {
            ViewModel.PropertyChanged -= _propChangedHandler;
            ViewModel.PropertyChanged += _propChangedHandler;

            OnLanguageChanged();
            OnThemeChanged();

            if (!ViewModel.HasActiveRoadmap)
            {
                await ViewModel.InitializeAsync();
            }
            else
            {
                await ViewModel.SyncProgressAsync();
            }

            Bindings.Update();
            UpdateTabButtonsState();
            RenderMilestoneTrack();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RoadmapPage] OnNavigatedTo error: {ex.Message}");
            App.LogCrash("RoadmapPage.OnNavigatedTo", ex);
        }
    }

    protected override void OnNavigatedFrom(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.PropertyChanged -= _propChangedHandler;
        _resizeDebounce?.Cancel();
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _resizeDebounce ??= new DebouncedAction(
                DispatcherQueue,
                TimeSpan.FromMilliseconds(75),
                () => UpdateResponsiveLayout(ActualWidth));

            SizeChanged -= Page_SizeChanged;
            SizeChanged += Page_SizeChanged;
            ActualThemeChanged -= Page_ActualThemeChanged;
            ActualThemeChanged += Page_ActualThemeChanged;

            double w = ActualWidth > 0 ? ActualWidth : (XamlRoot?.Size.Width ?? 1200);
            UpdateResponsiveLayout(w);
            Bindings.Update();
            UpdateTabButtonsState();
            RenderMilestoneTrack();

            DispatcherQueue.TryEnqueue(() =>
            {
                if (ActualWidth > 0)
                {
                    UpdateResponsiveLayout(ActualWidth);
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[RoadmapPage] Page_Loaded error: {ex.Message}");
            App.LogCrash("RoadmapPage.Page_Loaded", ex);
        }
    }

    private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _resizeDebounce?.Trigger();
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (width <= 0) return;

        // 1. Manage Roadmaps Header Responsive Layout
        if (ManageHeaderGrid != null && ManageTitleArea != null && ManageActionsScroller != null)
        {
            bool isManageCompact = width < 1240;
            if (isManageCompact)
            {
                ManageHeaderGrid.ColumnDefinitions[1].Width = new GridLength(0);
                Grid.SetRow(ManageTitleArea, 0);
                Grid.SetColumn(ManageTitleArea, 0);
                Grid.SetColumnSpan(ManageTitleArea, 2);

                Grid.SetRow(ManageActionsScroller, 1);
                Grid.SetColumn(ManageActionsScroller, 0);
                Grid.SetColumnSpan(ManageActionsScroller, 2);
                ManageActionsScroller.HorizontalAlignment = HorizontalAlignment.Left;
                ManageActionsScroller.Margin = new Thickness(0, 10, 0, 0);
            }
            else
            {
                ManageHeaderGrid.ColumnDefinitions[1].Width = GridLength.Auto;
                Grid.SetRow(ManageTitleArea, 0);
                Grid.SetColumn(ManageTitleArea, 0);
                Grid.SetColumnSpan(ManageTitleArea, 1);

                Grid.SetRow(ManageActionsScroller, 0);
                Grid.SetColumn(ManageActionsScroller, 1);
                Grid.SetColumnSpan(ManageActionsScroller, 1);
                ManageActionsScroller.HorizontalAlignment = HorizontalAlignment.Right;
                ManageActionsScroller.Margin = new Thickness(0);
            }
        }

        // 3. Empty State Presets Responsive Layout
        if (PresetsGrid != null && PresetCard1 != null && PresetCard2 != null && PresetCard3 != null)
        {
            if (width < ResponsiveBreakpoints.MediumMinWidth)
            {
                // 1-Column Layout
                PresetsGrid.ColumnDefinitions[1].Width = new GridLength(0);
                PresetsGrid.ColumnDefinitions[2].Width = new GridLength(0);

                Grid.SetRow(PresetCard1, 0);
                Grid.SetColumn(PresetCard1, 0);
                Grid.SetColumnSpan(PresetCard1, 1);

                Grid.SetRow(PresetCard2, 1);
                Grid.SetColumn(PresetCard2, 0);
                Grid.SetColumnSpan(PresetCard2, 1);

                Grid.SetRow(PresetCard3, 2);
                Grid.SetColumn(PresetCard3, 0);
                Grid.SetColumnSpan(PresetCard3, 1);
            }
            else if (width < 1240)
            {
                // 2-Column Layout
                PresetsGrid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
                PresetsGrid.ColumnDefinitions[2].Width = new GridLength(0);

                Grid.SetRow(PresetCard1, 0);
                Grid.SetColumn(PresetCard1, 0);
                Grid.SetColumnSpan(PresetCard1, 1);

                Grid.SetRow(PresetCard2, 0);
                Grid.SetColumn(PresetCard2, 1);
                Grid.SetColumnSpan(PresetCard2, 1);

                Grid.SetRow(PresetCard3, 1);
                Grid.SetColumn(PresetCard3, 0);
                Grid.SetColumnSpan(PresetCard3, 2);
            }
            else
            {
                // 3-Column Layout
                PresetsGrid.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star);
                PresetsGrid.ColumnDefinitions[2].Width = new GridLength(1, GridUnitType.Star);

                Grid.SetRow(PresetCard1, 0);
                Grid.SetColumn(PresetCard1, 0);
                Grid.SetColumnSpan(PresetCard1, 1);

                Grid.SetRow(PresetCard2, 0);
                Grid.SetColumn(PresetCard2, 1);
                Grid.SetColumnSpan(PresetCard2, 1);

                Grid.SetRow(PresetCard3, 0);
                Grid.SetColumn(PresetCard3, 2);
                Grid.SetColumnSpan(PresetCard3, 1);
            }
        }

        // 4. Overview Cards: 4-columns on wide screens, 2x2 grid on compact screens
        if (OverviewCardsGrid != null && OverviewCard1 != null && OverviewCard2 != null && OverviewCard3 != null && OverviewCard4 != null)
        {
            bool isCompact = width < 1050;
            OverviewCardsGrid.ColumnDefinitions[2].Width = isCompact ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            OverviewCardsGrid.ColumnDefinitions[3].Width = isCompact ? new GridLength(0) : new GridLength(1, GridUnitType.Star);

            Grid.SetRow(OverviewCard1, 0);
            Grid.SetColumn(OverviewCard1, 0);

            Grid.SetRow(OverviewCard2, 0);
            Grid.SetColumn(OverviewCard2, 1);

            Grid.SetRow(OverviewCard3, isCompact ? 1 : 0);
            Grid.SetColumn(OverviewCard3, isCompact ? 0 : 2);

            Grid.SetRow(OverviewCard4, isCompact ? 1 : 0);
            Grid.SetColumn(OverviewCard4, isCompact ? 1 : 3);
        }

        // 5. Track List + Inspector Workspace: Side-by-side on wide screens, stacked vertically on compact screens
        if (RoadmapWorkspaceGrid != null && InspectorHostBorder != null)
        {
            bool isCompact = width < 1050;
            var leftContainer = (FrameworkElement?)TrackWorkspaceLeftPanel;
            if (isCompact)
            {
                RoadmapWorkspaceGrid.ColumnDefinitions[1].Width = new GridLength(0);
                if (leftContainer != null)
                {
                    Grid.SetRow(leftContainer, 0);
                    Grid.SetColumn(leftContainer, 0);
                    leftContainer.Margin = new Thickness(0);
                }

                Grid.SetRow(InspectorHostBorder, 1);
                Grid.SetColumn(InspectorHostBorder, 0);
                InspectorHostBorder.Margin = new Thickness(0, 16, 0, 0);
            }
            else
            {
                RoadmapWorkspaceGrid.ColumnDefinitions[1].Width = new GridLength(380);
                if (leftContainer != null)
                {
                    Grid.SetRow(leftContainer, 0);
                    Grid.SetColumn(leftContainer, 0);
                    leftContainer.Margin = new Thickness(0, 0, 16, 0);
                }

                Grid.SetRow(InspectorHostBorder, 0);
                Grid.SetColumn(InspectorHostBorder, 1);
                InspectorHostBorder.Margin = new Thickness(0);
            }
        }
    }

    private void UpdateTabButtonsState()
    {
        if (TrackViewTabButton == null || ManageViewTabButton == null) return;

        var accentBg = GetThemeBrush("AccentFillColorDefaultBrush");
        var accentFg = GetThemeBrush("TextOnAccentFillColorPrimaryBrush");
        var transparent = new SolidColorBrush(Colors.Transparent);
        var normalFg = GetThemeBrush("TextFillColorPrimaryBrush");

        // Tab 1: Track View
        TrackViewTabButton.Background = ViewModel.IsTrackView ? accentBg : transparent;
        TrackViewTabButton.Foreground = ViewModel.IsTrackView ? accentFg : normalFg;

        // Tab 2: Manage Goals View
        ManageViewTabButton.Background = ViewModel.IsManageView ? accentBg : transparent;
        ManageViewTabButton.Foreground = ViewModel.IsManageView ? accentFg : normalFg;
    }

    private Brush GetThemeBrush(string key)
    {
        return ThemeResourceHelper.GetThemeBrush(this, key)
            ?? new SolidColorBrush(Colors.Transparent);
    }

    private void SwitchToTrackView_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SetViewMode(0);
        UpdateTabButtonsState();
        Bindings.Update();
    }

    private void SwitchToManageView_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SetViewMode(1);
        UpdateTabButtonsState();
        Bindings.Update();
    }
}
