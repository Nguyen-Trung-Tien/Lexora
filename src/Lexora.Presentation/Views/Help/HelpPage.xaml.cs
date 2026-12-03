using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.Foundation;

namespace Lexora.Presentation.Views.Help;

public sealed partial class HelpPage : Page, ILocalizableView, IThemeAwareView
{
    public HelpViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }

    private readonly INavigationService _navigationService;

    private readonly System.ComponentModel.PropertyChangedEventHandler _propChangedHandler;
    private readonly TypedEventHandler<FrameworkElement, object> _themeChangedHandler;

    public HelpPage()
    {
        NavigationCacheMode = NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<HelpViewModel>();
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();

        InitializeComponent();

        _themeChangedHandler = (s, e) => OnThemeChanged();

        _propChangedHandler = (s, e) =>
        {
            if (e.PropertyName == nameof(ViewModel.SelectedCategory))
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    UpdateFilterPillsState();
                    UpdateGuidesLayout();
                });
            }
            else if (e.PropertyName == nameof(ViewModel.SearchQuery))
            {
                DispatcherQueue.TryEnqueue(UpdateGuidesLayout);
            }
        };

        SizeChanged += (s, e) => UpdateGuidesLayout();

        Loaded += (s, e) =>
        {
            ActualThemeChanged -= _themeChangedHandler;
            ActualThemeChanged += _themeChangedHandler;
            ViewModel.PropertyChanged -= _propChangedHandler;
            ViewModel.PropertyChanged += _propChangedHandler;
            UpdateGuidesLayout();
        };

        Unloaded += (s, e) =>
        {
            ActualThemeChanged -= _themeChangedHandler;
            ViewModel.PropertyChanged -= _propChangedHandler;
        };
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is string targetCategory && !string.IsNullOrWhiteSpace(targetCategory))
        {
            ViewModel.SelectCategory(targetCategory);
            UpdateFilterPillsState();
        }
        else
        {
            UpdateFilterPillsState();
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_navigationService.CanGoBack)
        {
            _navigationService.GoBack();
        }
        else
        {
            _navigationService.Navigate(typeof(Views.Settings.SettingsPage));
        }
    }

    private void HelpPage_Loaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged -= _themeChangedHandler;
        ActualThemeChanged += _themeChangedHandler;

        ViewModel.PropertyChanged -= _propChangedHandler;
        ViewModel.PropertyChanged += _propChangedHandler;

        UpdateFilterPillsState();
        UpdateGuidesLayout();
        DispatcherQueue.TryEnqueue(UpdateScrollButtonsVisibility);
    }

    private void UpdateGuidesLayout()
    {
        if (GuidesLayout == null) return;
        int count = ViewModel.FilteredGuides.Count;
        GuidesLayout.MaximumRowsOrColumns = (count <= 1 || ActualWidth < 960) ? 1 : 2;
    }

    private void UpdateScrollButtonsVisibility()
    {
        if (CategoryScrollViewer == null || ScrollPillsLeftBtn == null || ScrollPillsRightBtn == null) return;

        double offset = CategoryScrollViewer.HorizontalOffset;
        double maxOffset = CategoryScrollViewer.ScrollableWidth;

        ScrollPillsLeftBtn.Visibility = offset > 4 ? Visibility.Visible : Visibility.Collapsed;
        ScrollPillsRightBtn.Visibility = (maxOffset - offset) > 4 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void CategoryScrollViewer_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
    {
        UpdateScrollButtonsVisibility();
    }

    private void CategoryScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateScrollButtonsVisibility();
    }

    private void CategoryScrollViewer_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        var delta = e.GetCurrentPoint(CategoryScrollViewer).Properties.MouseWheelDelta;
        if (delta != 0)
        {
            CategoryScrollViewer.ChangeView(CategoryScrollViewer.HorizontalOffset - delta, null, null, true);
            e.Handled = true;
        }
    }

    private void ScrollPillsLeft_Click(object sender, RoutedEventArgs e)
    {
        if (CategoryScrollViewer == null) return;
        CategoryScrollViewer.ChangeView(Math.Max(0, CategoryScrollViewer.HorizontalOffset - 220), null, null, false);
    }

    private void ScrollPillsRight_Click(object sender, RoutedEventArgs e)
    {
        if (CategoryScrollViewer == null) return;
        CategoryScrollViewer.ChangeView(Math.Min(CategoryScrollViewer.ScrollableWidth, CategoryScrollViewer.HorizontalOffset + 220), null, null, false);
    }

    public void OnLanguageChanged()
    {
        ViewModel.RebuildDisplayItems();
        ViewModel.ApplyFilter();
        Bindings.Update();
        UpdateFilterPillsState();
        UpdateGuidesLayout();
        DispatcherQueue.TryEnqueue(UpdateScrollButtonsVisibility);
    }

    public void OnThemeChanged()
    {
        UpdateFilterPillsState();
    }

    private void FilterButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string category)
        {
            ViewModel.SelectCategory(category);
            UpdateFilterPillsState();
            UpdateGuidesLayout();
            btn.StartBringIntoView();
        }
    }

    private void ResetFilterButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ResetFilter();
        UpdateFilterPillsState();
        UpdateGuidesLayout();
    }

    private void GuideActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string targetTag)
        {
            ViewModel.NavigateToTarget(targetTag);
        }
    }

    private void UpdateFilterPillsState()
    {
        var activeCategory = ViewModel.SelectedCategory;

        SetPillState(FilterBtnAll, string.Equals(activeCategory, "All", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnGettingStarted, string.Equals(activeCategory, "GettingStarted", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnVocabulary, string.Equals(activeCategory, "Vocabulary", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnSpacedRepetition, string.Equals(activeCategory, "SpacedRepetition", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnRoadmap, string.Equals(activeCategory, "Roadmap", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnKnowledgeGraph, string.Equals(activeCategory, "KnowledgeGraph", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnListeningLab, string.Equals(activeCategory, "ListeningLab", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnTestMode, string.Equals(activeCategory, "TestMode", StringComparison.OrdinalIgnoreCase));
        SetPillState(FilterBtnBackupSettings, string.Equals(activeCategory, "BackupAndSettings", StringComparison.OrdinalIgnoreCase));
    }

    private static void SetPillState(Button button, bool isActive)
    {
        if (isActive)
        {
            button.Style = App.Current.Resources.TryGetValue("AccentButtonStyle", out var accentStyle)
                ? (Style)accentStyle
                : null;
        }
        else
        {
            button.Style = App.Current.Resources.TryGetValue("DefaultButtonStyle", out var defaultStyle)
                ? (Style)defaultStyle
                : null;
        }
    }

    private async void OpenReleaseNotesLog_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var xamlRoot = this.XamlRoot ?? App.Current?.MainWindow?.Content?.XamlRoot;
            if (xamlRoot == null || App.Current?.Services == null) return;

            var releaseNotesService = App.Current.Services.GetRequiredService<Lexora.Application.Interfaces.IReleaseNotesService>();
            var notes = await releaseNotesService.GetAllReleaseNotesAsync();
            var dialog = new ReleaseNotesLogDialog(notes, Loc);
            await dialog.ShowAsyncSafe(xamlRoot);
        }, nameof(OpenReleaseNotesLog_Click));
    }
}
