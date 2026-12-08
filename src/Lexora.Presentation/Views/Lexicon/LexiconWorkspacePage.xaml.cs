using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class LexiconWorkspacePage : Page, ILocalizableView, IThemeAwareView, IScopedPage
{
    public VocabularyViewModel VocabularyVm { get; }
    public object? ScopedViewModel => VocabularyVm;
    public ILocalizationService Loc { get; }

    private DictionarySubView? _dictionarySubView;
    private TopicsSubView? _topicsSubView;
    private LearningStorageSubView? _storageSubView;
    private HomophonesSubView? _homophonesSubView;
    private KnowledgeGraphSubView? _knowledgeGraphSubView;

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
        if (e.Parameter is string tabTag)
        {
            SelectTabByTag(tabTag);
        }
        else if (SubViewHost.Content == null)
        {
            ShowSubView("Dictionary");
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
        SubViewHost.Content = tag switch
        {
            "Topics" => GetOrCreateTopicsSubView(),
            "LearningStorage" => _storageSubView ??= new LearningStorageSubView(scopeProvider.GetRequiredService<LearningStorageViewModel>()),
            "Homophones" => _homophonesSubView ??= new HomophonesSubView(scopeProvider.GetRequiredService<HomophonesViewModel>()),
            "KnowledgeGraph" => _knowledgeGraphSubView ??= new KnowledgeGraphSubView(scopeProvider.GetRequiredService<KnowledgeGraphViewModel>()),
            _ => _dictionarySubView ??= new DictionarySubView(VocabularyVm)
        };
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
        Bindings.Update();
    }
}
