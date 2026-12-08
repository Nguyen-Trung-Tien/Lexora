using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class LexiconWorkspacePage : Page, ILocalizableView, IThemeAwareView, IScopedPage, IHubNavigable
{
    public VocabularyViewModel VocabularyVm { get; }
    public object? ScopedViewModel => VocabularyVm;
    public ILocalizationService Loc { get; }

    private DictionarySubView? _dictionarySubView;
    private TopicsSubView? _topicsSubView;
    private LearningStorageSubView? _storageSubView;
    private HomophonesSubView? _homophonesSubView;
    private KnowledgeGraphSubView? _knowledgeGraphSubView;
    private int _previousTabIndex;

    public LexiconWorkspacePage()
    {
        NavigationCacheMode = NavigationCacheMode.Disabled;
        VocabularyVm = App.Current.Services.GetRequiredService<VocabularyViewModel>();
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();

        InitializeComponent();
        LexiconSelectorBar.SelectedItem = TabDictionary;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is HubNavigationParameter hubParam)
        {
            ApplyHubNavigation(hubParam);
        }
        else if (e.Parameter is string tabTag)
        {
            SelectTabByTag(tabTag);
        }
        else if (SubViewHost.Content == null)
        {
            ShowSubView(LexiconSubTabs.Dictionary);
        }
    }

    public void ApplyHubNavigation(HubNavigationParameter parameter)
    {
        var targetTab = string.IsNullOrWhiteSpace(parameter.SubTab) ? LexiconSubTabs.Dictionary : parameter.SubTab;
        SelectTabByTag(targetTab);

        if (parameter.Payload != null)
        {
            ApplyPayloadToActiveSubView(targetTab, parameter.Payload);
        }
    }

    private void ApplyPayloadToActiveSubView(string tabTag, object payload)
    {
        switch (tabTag)
        {
            case LexiconSubTabs.Dictionary when payload is string searchTerm && !string.IsNullOrWhiteSpace(searchTerm):
                _ = VocabularyVm.ApplySearchTermAsync(searchTerm);
                break;
            case LexiconSubTabs.Dictionary when payload is Guid targetWordId && targetWordId != Guid.Empty:
                _ = SelectDictionaryWordByIdAsync(targetWordId);
                break;
            case LexiconSubTabs.Homophones when payload is string homophoneTerm && !string.IsNullOrWhiteSpace(homophoneTerm):
                if (_homophonesSubView != null)
                {
                    _homophonesSubView.ViewModel.SearchQuery = homophoneTerm;
                    _ = _homophonesSubView.ViewModel.LoadGroupsAsync();
                }
                break;
            case LexiconSubTabs.KnowledgeGraph when payload is Guid wordId && wordId != Guid.Empty:
                if (_knowledgeGraphSubView != null)
                {
                    _ = _knowledgeGraphSubView.ViewModel.LoadGraphAsync(wordId);
                }
                break;
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        _dictionarySubView?.Cleanup();
        _topicsSubView?.Cleanup();
        _storageSubView?.Cleanup();
        _homophonesSubView?.Cleanup();
        _knowledgeGraphSubView?.Cleanup();

        if (_storageSubView != null) _storageSubView.ViewModel.Dispose();
        if (_homophonesSubView != null) _homophonesSubView.ViewModel.Dispose();
        if (_knowledgeGraphSubView != null) _knowledgeGraphSubView.ViewModel.Dispose();
    }

    public void SelectTabByTag(string tag)
    {
        var item = LexiconSelectorBar.Items.FirstOrDefault(i =>
            string.Equals(i.Tag?.ToString(), tag, StringComparison.OrdinalIgnoreCase));
        if (item != null)
        {
            LexiconSelectorBar.SelectedItem = item;
        }
    }

    private void LexiconSelectorBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        if (sender.SelectedItem?.Tag is string tag)
        {
            ShowSubView(tag);
        }
    }

    private void ShowSubView(string tag)
    {
        var scopeProvider = App.GetScopeProviderFor(VocabularyVm);
        (FrameworkElement subView, int newIndex) = tag switch
        {
            "Topics" => ((FrameworkElement)GetOrCreateTopicsSubView(), 1),
            "Homophones" => (_homophonesSubView ??= new HomophonesSubView(scopeProvider.GetRequiredService<HomophonesViewModel>()), 2),
            "LearningStorage" => (_storageSubView ??= new LearningStorageSubView(scopeProvider.GetRequiredService<LearningStorageViewModel>()), 3),
            "KnowledgeGraph" => (_knowledgeGraphSubView ??= new KnowledgeGraphSubView(scopeProvider.GetRequiredService<KnowledgeGraphViewModel>()), 4),
            _ => (_dictionarySubView ??= new DictionarySubView(VocabularyVm), 0)
        };

        bool isInitial = SubViewHost.Content == null;
        bool fromRight = newIndex >= _previousTabIndex;
        _previousTabIndex = newIndex;
        SubViewHost.Content = subView;

        if (!isInitial)
        {
            Motion.CompositionMotion.SchedulePostLayoutTabEntrance(subView, fromRight);
        }
    }

    private async Task SelectDictionaryWordByIdAsync(Guid wordId)
    {
        if (VocabularyVm.Words.Count == 0)
        {
            await VocabularyVm.InitializeAsync();
        }
        var match = VocabularyVm.Words.FirstOrDefault(w => w.Id == wordId);
        if (match != null)
        {
            VocabularyVm.SelectedWord = match;
        }
    }

    private TopicsSubView GetOrCreateTopicsSubView()
    {
        if (_topicsSubView == null)
        {
            _topicsSubView = new TopicsSubView(VocabularyVm);
            _topicsSubView.TopicSelectedForFilter += OnTopicSelectedForFilter;
        }
        return _topicsSubView;
    }

    private async void OnTopicSelectedForFilter(object? sender, Guid topicId)
    {
        VocabularyVm.SelectedTopicId = topicId;
        SelectTabByTag("Dictionary");
        await VocabularyVm.LoadWordsAsync();
        _dictionarySubView?.SyncTopicFilterBanner();
    }

    public void OnLanguageChanged()
    {
        TabDictionary.Text = Loc.GetString("Lexicon_TabDictionary");
        TabTopics.Text = Loc.GetString("Lexicon_TabTopics");
        TabStorage.Text = Loc.GetString("Lexicon_TabStorage");
        TabHomophones.Text = Loc.GetString("Lexicon_TabHomophones");
        TabKnowledgeGraph.Text = Loc.GetString("Lexicon_TabKnowledgeGraph");
        _dictionarySubView?.OnLanguageChanged();
        _topicsSubView?.OnLanguageChanged();
        _storageSubView?.OnLanguageChanged();
        _homophonesSubView?.OnLanguageChanged();
        _knowledgeGraphSubView?.OnLanguageChanged();
        Bindings.Update();
    }

    public void OnThemeChanged()
    {
        _knowledgeGraphSubView?.OnThemeChanged();
        Bindings.Update();
    }
}
