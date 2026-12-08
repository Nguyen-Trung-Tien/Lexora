using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Test;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Lexora.Presentation.Views.PracticeArena;

public sealed partial class PracticeArenaPage : Page, ILocalizableView, IThemeAwareView, IHubNavigable
{
    private readonly ILocalizationService _localizationService;
    private string _activeTab = PracticeSubTabs.Review;
    private int _previousTabIndex = 0;
    private object? _pendingParam;

    public PracticeArenaPage()
    {
        _localizationService = App.Current.Services.GetRequiredService<ILocalizationService>();
        InitializeComponent();
        UpdateLocalizedLabels();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);

        if (e.Parameter is HubNavigationParameter hubParam)
        {
            ApplyHubNavigation(hubParam);
            return;
        }

        if (e.Parameter is string tabTag && !string.IsNullOrWhiteSpace(tabTag))
        {
            SelectTab(tabTag);
            return;
        }

        if (e.Parameter != null)
        {
            SelectTab(PracticeSubTabs.Test, e.Parameter);
            return;
        }

        if (ArenaContentFrame.Content == null)
        {
            SelectTab(PracticeSubTabs.Review);
        }
        else if (ArenaContentFrame.CurrentSourcePageType is { } activePageType)
        {
            App.Current.Services.GetService<IShortcutManager>()?.SetCurrentPage(activePageType);
        }
    }

    public void ApplyHubNavigation(HubNavigationParameter parameter)
    {
        var tab = string.IsNullOrWhiteSpace(parameter.SubTab) ? PracticeSubTabs.Review : parameter.SubTab;
        SelectTab(tab, parameter.Payload);
    }

    public void SelectTab(string tabTag, object? parameter = null)
    {
        var normalized = string.Equals(tabTag, PracticeSubTabs.Test, StringComparison.OrdinalIgnoreCase)
            ? PracticeSubTabs.Test
            : PracticeSubTabs.Review;

        _activeTab = normalized;
        _pendingParam = parameter;

        var targetItem = normalized == PracticeSubTabs.Review ? TabReview : TabTest;
        if (!ReferenceEquals(ArenaSelectorBar.SelectedItem, targetItem))
        {
            ArenaSelectorBar.SelectedItem = targetItem;
        }
        else
        {
            NavigateToTab(normalized, parameter);
        }
    }

    private void ArenaSelectorBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        if (sender.SelectedItem is SelectorBarItem item && item.Tag is string tag)
        {
            var param = string.Equals(tag, _activeTab, StringComparison.OrdinalIgnoreCase) ? _pendingParam : null;
            _pendingParam = null;
            _activeTab = tag;
            NavigateToTab(tag, param);
        }
    }

    private void NavigateToTab(string tag, object? parameter)
    {
        bool isReview = string.Equals(tag, PracticeSubTabs.Review, StringComparison.OrdinalIgnoreCase);
        Type targetPage = isReview ? typeof(ReviewPage) : typeof(TestPage);
        int newIndex = isReview ? 0 : 1;

        if (ArenaContentFrame.CurrentSourcePageType == targetPage && parameter == null)
        {
            App.Current.Services.GetService<IShortcutManager>()?.SetCurrentPage(targetPage);
            return;
        }

        bool isInitial = ArenaContentFrame.Content == null;
        bool fromRight = newIndex >= _previousTabIndex;
        _previousTabIndex = newIndex;

        ArenaContentFrame.Navigate(targetPage, parameter, new SuppressNavigationTransitionInfo());
        if (!isInitial && ArenaContentFrame.Content is FrameworkElement contentEl)
        {
            Motion.CompositionMotion.SchedulePostLayoutTabEntrance(contentEl, fromRight);
        }
        App.Current.Services.GetService<IShortcutManager>()?.SetCurrentPage(targetPage);
    }

    private async void OpenListeningLab_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            using var scope = App.Current.Services.CreateScope();
            var labService = scope.ServiceProvider.GetRequiredService<IPronunciationListeningLabService>();
            var audioService = scope.ServiceProvider.GetService<IAudioPlayerService>();
            var dialog = new ListeningLabDialog(labService, _localizationService, audioService);
            await dialog.ShowAsyncSafe(this.XamlRoot);
        }, nameof(OpenListeningLab_Click));
    }

    public void OnLanguageChanged()
    {
        UpdateLocalizedLabels();
        if (ArenaContentFrame.Content is ILocalizableView child)
        {
            child.OnLanguageChanged();
        }
    }

    public void OnThemeChanged()
    {
        if (ArenaContentFrame.Content is IThemeAwareView child)
        {
            child.OnThemeChanged();
        }
    }

    private void UpdateLocalizedLabels()
    {
        TabReview.Text = _localizationService.GetString("Nav_Review");
        TabTest.Text = _localizationService.GetString("Nav_Test");
        ListeningLabLabel.Text = _localizationService.GetString("Dashboard_ListeningLabAction");
    }
}
