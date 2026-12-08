using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.Views.MemoryTips;
using Lexora.Presentation.Views.Phrases;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace Lexora.Presentation.Views.Grammar;

public sealed partial class GrammarWorkspacePage : Page, ILocalizableView, IThemeAwareView, IHubNavigable
{
    private readonly ILocalizationService _localizationService;
    private string _activeTab = "Grammar";
    private int _previousTabIndex;
    private object? _pendingParam;

    public GrammarWorkspacePage()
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
            SelectTab(GrammarSubTabs.Grammar, e.Parameter);
            return;
        }

        if (GrammarContentFrame.Content == null)
        {
            SelectTab(GrammarSubTabs.Grammar);
        }
        else if (GrammarContentFrame.CurrentSourcePageType is { } activePageType)
        {
            App.Current.Services.GetService<IShortcutManager>()?.SetCurrentPage(activePageType);
        }
    }

    public void ApplyHubNavigation(HubNavigationParameter parameter)
    {
        var tab = string.IsNullOrWhiteSpace(parameter.SubTab) ? GrammarSubTabs.Grammar : parameter.SubTab;
        SelectTab(tab, parameter.Payload);
    }

    public void SelectTab(string tabTag, object? parameter = null)
    {
        _activeTab = tabTag;
        _pendingParam = parameter;

        var targetItem = tabTag switch
        {
            _ when string.Equals(tabTag, "Phrases", StringComparison.OrdinalIgnoreCase) => TabPhrases,
            _ when string.Equals(tabTag, "MemoryTips", StringComparison.OrdinalIgnoreCase) => TabMemoryTips,
            _ => TabGrammar
        };

        if (!ReferenceEquals(GrammarSelectorBar.SelectedItem, targetItem))
        {
            GrammarSelectorBar.SelectedItem = targetItem;
        }
        else
        {
            NavigateToTab(tabTag, parameter);
        }
    }

    private void GrammarSelectorBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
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
        (Type targetPage, int newIndex) = tag switch
        {
            _ when string.Equals(tag, "Phrases", StringComparison.OrdinalIgnoreCase) => (typeof(PhrasesPage), 1),
            _ when string.Equals(tag, "MemoryTips", StringComparison.OrdinalIgnoreCase) => (typeof(MemoryTipsPage), 2),
            _ => (typeof(GrammarPage), 0)
        };

        if (GrammarContentFrame.CurrentSourcePageType == targetPage && parameter == null)
        {
            return;
        }

        bool isInitial = GrammarContentFrame.Content == null;
        bool fromRight = newIndex >= _previousTabIndex;
        _previousTabIndex = newIndex;

        GrammarContentFrame.Navigate(targetPage, parameter, new SuppressNavigationTransitionInfo());
        if (!isInitial && GrammarContentFrame.Content is FrameworkElement contentEl)
        {
            Motion.CompositionMotion.SchedulePostLayoutTabEntrance(contentEl, fromRight);
        }
        App.Current.Services.GetService<IShortcutManager>()?.SetCurrentPage(targetPage);
    }

    private void UpdateLocalizedLabels()
    {
        TabGrammar.Text = _localizationService.GetString("Nav_Grammar");
        TabPhrases.Text = _localizationService.GetString("Nav_Phrases");
        TabMemoryTips.Text = _localizationService.GetString("Nav_MemoryTips");
    }

    public void OnLanguageChanged()
    {
        UpdateLocalizedLabels();
        if (GrammarContentFrame.Content is ILocalizableView localizable)
        {
            localizable.OnLanguageChanged();
        }
    }

    public void OnThemeChanged()
    {
        if (GrammarContentFrame.Content is IThemeAwareView themeAware)
        {
            themeAware.OnThemeChanged();
        }
    }
}
