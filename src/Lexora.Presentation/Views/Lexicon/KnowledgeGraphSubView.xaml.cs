using Lexora.Application.DTOs;
using Lexora.Domain.Enums;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class KnowledgeGraphSubView : UserControl
{
    public KnowledgeGraphViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private DispatcherTimer? _searchDebounceTimer;
    private CancellationTokenSource? _viewCts;
    private bool _isInitializingFilters;

    public KnowledgeGraphSubView(KnowledgeGraphViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += async (_, _) =>
        {
            _isInitializingFilters = true;
            try
            {
                CefrFilterCombo.ItemsSource = Enum.GetValues<CefrLevel>().ToList();
                CefrFilterCombo.SelectedItem = ViewModel.SelectedLevelFilter ?? CefrLevel.None;
            }
            finally
            {
                _isInitializingFilters = false;
            }

            _viewCts?.Cancel();
            _viewCts?.Dispose();
            _viewCts = new CancellationTokenSource();
            await ViewModel.InitializeAsync(null, _viewCts.Token);
            SyncCollectionState();
        };
    }

    public void Cleanup()
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        if (_searchDebounceTimer != null)
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Tick -= SearchDebounceTimer_Tick;
            _searchDebounceTimer = null;
        }
        _viewCts?.Cancel();
        _viewCts?.Dispose();
        _viewCts = null;
    }

    public void OnLanguageChanged()
    {
        ViewModel.UpdateLocalizedTexts();
        Bindings.Update();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(KnowledgeGraphViewModel.IsCatalogLoading) or nameof(KnowledgeGraphViewModel.PagedConcepts))
        {
            SyncCollectionState();
        }
    }

    private void SyncCollectionState()
    {
        if (ViewModel.IsCatalogLoading)
            ConceptsCollectionView.State = CollectionViewState.Loading;
        else if (ViewModel.PagedConcepts.Count > 0)
            ConceptsCollectionView.State = CollectionViewState.Populated;
        else if (!string.IsNullOrWhiteSpace(ViewModel.SearchQuery) || ViewModel.SelectedLevelFilter.HasValue)
            ConceptsCollectionView.State = CollectionViewState.FilteredEmpty;
        else
            ConceptsCollectionView.State = CollectionViewState.Empty;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        await ViewModel.PerformSearchAsync(SearchBox.Text ?? string.Empty, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void CefrFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        var level = CefrFilterCombo.SelectedItem is CefrLevel l && l != CefrLevel.None ? l : (CefrLevel?)null;
        await ViewModel.FilterByLevelAsync(level, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadCatalogPageAsync(1, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void ConceptsCollectionView_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadCatalogPageAsync(1, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void ConceptsCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        CefrFilterCombo.SelectedItem = CefrLevel.None;
        await ViewModel.PerformSearchAsync(string.Empty, _viewCts?.Token ?? CancellationToken.None);
        await ViewModel.FilterByLevelAsync(null, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void ConceptsCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.FirstOrDefault() is KnowledgeGraphConceptSummaryDto concept)
        {
            await ViewModel.LoadGraphAsync(concept.Id, false, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.PreviousPageAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.NextPageAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void BackHistory_Click(object sender, RoutedEventArgs e) =>
        await ViewModel.NavigateBackAsync(_viewCts?.Token ?? CancellationToken.None);

    private async void PlayCenterUk_Click(object sender, RoutedEventArgs e) =>
        await ViewModel.PlayCenterPronunciationAsync("uk");

    private async void PlayCenterUs_Click(object sender, RoutedEventArgs e) =>
        await ViewModel.PlayCenterPronunciationAsync("us");

    private void CategoryFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string category })
        {
            ViewModel.SelectedCategoryFilter = category;
        }
    }

    private async void PivotNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: GraphNodeDto node })
        {
            await ViewModel.PivotToNodeAsync(node.Id, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private async void PlayNodeAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: GraphNodeDto node })
        {
            await ViewModel.PlayTermPronunciationAsync(node.Term, "us");
        }
    }

    private void PreviewNode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement anchor && anchor.Tag is GraphNodeDto node)
        {
            ViewModel.SelectNode(node);
            var panel = new StackPanel { Spacing = 8, MaxWidth = 300 };
            panel.Children.Add(new TextBlock { Text = node.Term, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            if (!string.IsNullOrWhiteSpace(node.Ipa))
            {
                panel.Children.Add(new TextBlock { Text = node.Ipa, Opacity = 0.75 });
            }
            panel.Children.Add(new TextBlock { Text = node.MeaningVi, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrWhiteSpace(node.ExampleSentenceEn))
            {
                panel.Children.Add(new TextBlock { Text = node.ExampleSentenceEn, FontStyle = Windows.UI.Text.FontStyle.Italic, TextWrapping = TextWrapping.Wrap });
            }

            var flyout = new Flyout { Content = panel };
            flyout.ShowAt(anchor);
        }
    }
}
