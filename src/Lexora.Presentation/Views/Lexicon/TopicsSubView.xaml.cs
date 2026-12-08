using System.Collections.ObjectModel;
using System.ComponentModel;
using Lexora.Application.DTOs;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.Views.Vocabulary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class TopicsSubView : UserControl, INotifyPropertyChanged
{
    public VocabularyViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private readonly ObservableCollection<ContextUnitDto> _displayedTopics = new();
    private readonly List<ContextUnitDto> _filteredTopics = new();
    private readonly HashSet<Guid> _selectedTopicIds = new();
    private DispatcherTimer? _searchDebounceTimer;
    private bool _isSelectionMode;
    private int _currentPage = 1;
    private const int PageSize = 12;

    public event EventHandler<Guid>? TopicSelectedForFilter;
    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsSelectionMode
    {
        get => _isSelectionMode;
        set
        {
            if (_isSelectionMode != value)
            {
                _isSelectionMode = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelectionMode)));
                UpdateSelectionModeUI();
            }
        }
    }

    public TopicsSubView(VocabularyViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _confirmDialogService = App.Current.Services.GetRequiredService<IConfirmDialogService>();
        _toastService = App.Current.Services.GetRequiredService<IToastNotificationService>();

        InitializeComponent();

        TopicsCollectionView.ItemsSource = _displayedTopics;

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += async (_, _) =>
        {
            await RefreshTopicsAsync();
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
    }

    public void OnLanguageChanged()
    {
        UpdateSelectionSummary();
        UpdateFooterCount();
        Bindings.Update();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(VocabularyViewModel.ContextUnits) or nameof(VocabularyViewModel.IsLoading))
        {
            ApplySearchFilter();
        }
    }

    public async Task RefreshTopicsAsync()
    {
        TopicsCollectionView.State = CollectionViewState.Loading;
        await ViewModel.LoadContextUnitsAsync();
        await ViewModel.LoadFiltersAsync();
        ApplySearchFilter();
    }

    private void ApplySearchFilter()
    {
        var query = (SearchBox.Text ?? string.Empty).Trim();
        _filteredTopics.Clear();

        var source = ViewModel.ContextUnits.Where(u => u.Id != Guid.Empty);
        if (!string.IsNullOrWhiteSpace(query))
        {
            source = source.Where(u =>
                u.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(u.Description) && u.Description.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        _filteredTopics.AddRange(source);
        _currentPage = 1;
        RefreshPagedTopics(query);
    }

    private void RefreshPagedTopics(string? query = null)
    {
        int totalPages = Math.Max(1, (int)Math.Ceiling(_filteredTopics.Count / (double)PageSize));
        if (_currentPage > totalPages) _currentPage = totalPages;
        if (_currentPage < 1) _currentPage = 1;

        _displayedTopics.Clear();
        foreach (var item in _filteredTopics.Skip((_currentPage - 1) * PageSize).Take(PageSize))
        {
            _displayedTopics.Add(item);
        }

        if (_displayedTopics.Count > 0)
        {
            TopicsCollectionView.State = CollectionViewState.Populated;
        }
        else if (!string.IsNullOrWhiteSpace(query ?? SearchBox.Text))
        {
            TopicsCollectionView.State = CollectionViewState.FilteredEmpty;
        }
        else
        {
            TopicsCollectionView.State = CollectionViewState.Empty;
        }

        PrevPageButton.IsEnabled = _currentPage > 1;
        NextPageButton.IsEnabled = _currentPage < totalPages;
        PageInfoText.Text = $"{_currentPage} / {totalPages}";
        UpdateFooterCount();
    }

    private void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage > 1)
        {
            _currentPage--;
            RefreshPagedTopics();
        }
    }

    private void NextPage_Click(object sender, RoutedEventArgs e)
    {
        int totalPages = Math.Max(1, (int)Math.Ceiling(_filteredTopics.Count / (double)PageSize));
        if (_currentPage < totalPages)
        {
            _currentPage++;
            RefreshPagedTopics();
        }
    }

    private void UpdateFooterCount()
    {
        TopicCountFooterText.Text = string.Format(Loc.GetString("Topics_TotalCount"), _filteredTopics.Count);
    }

    private void UpdateSelectionModeUI()
    {
        TopicsCollectionView.SelectionMode = IsSelectionMode ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single;
        if (!IsSelectionMode)
        {
            _selectedTopicIds.Clear();
        }
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        int count = _selectedTopicIds.Count;
        SelectedCountText.Text = string.Format(Loc.GetString("Selection_SelectedCount"), count);
        BulkDeleteButton.IsEnabled = count > 0;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        ApplySearchFilter();
    }

    private void SelectModeToggle_Click(object sender, RoutedEventArgs e)
    {
        IsSelectionMode = SelectModeToggle.IsChecked == true;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        _selectedTopicIds.Clear();
        foreach (var topic in _displayedTopics)
        {
            _selectedTopicIds.Add(topic.Id);
        }
        TopicsCollectionView.SelectAll();
        UpdateSelectionSummary();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        _selectedTopicIds.Clear();
        TopicsCollectionView.ClearSelection();
        UpdateSelectionSummary();
    }

    private void TopicsCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsSelectionMode) return;

        foreach (var added in e.AddedItems.OfType<ContextUnitDto>())
        {
            _selectedTopicIds.Add(added.Id);
        }
        foreach (var removed in e.RemovedItems.OfType<ContextUnitDto>())
        {
            _selectedTopicIds.Remove(removed.Id);
        }
        UpdateSelectionSummary();
    }

    private void TopicsCollectionView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (IsSelectionMode) return;
        if (e.ClickedItem is ContextUnitDto topic)
        {
            TopicSelectedForFilter?.Invoke(this, topic.Id);
        }
    }

    private async void TopicsCollectionView_RetryRequested(object sender, RoutedEventArgs e) => await RefreshTopicsAsync();

    private void TopicsCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        ApplySearchFilter();
    }

    private async void TopicsCollectionView_EmptyActionRequested(object sender, RoutedEventArgs e) => await OpenTopicEditorAsync(null);
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshTopicsAsync();
    private async void AddTopic_Click(object sender, RoutedEventArgs e) => await OpenTopicEditorAsync(null);

    private async void NewTopicAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await OpenTopicEditorAsync(null);
    }

    private async void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await RefreshTopicsAsync();
    }

    private async void DeleteTopicAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (IsSelectionMode && _selectedTopicIds.Count > 0)
        {
            args.Handled = true;
            await BulkDeleteWithConfirmAsync();
        }
        else if (TopicsCollectionView.SelectedItem is ContextUnitDto selected)
        {
            args.Handled = true;
            await DeleteTopicWithConfirmAsync(selected);
        }
    }

    private void FilterByTopic_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ContextUnitDto topic })
        {
            TopicSelectedForFilter?.Invoke(this, topic.Id);
        }
    }

    private async void EditTopic_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ContextUnitDto topic })
        {
            await OpenTopicEditorAsync(topic);
        }
    }

    private async void DeleteTopic_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ContextUnitDto topic })
        {
            await DeleteTopicWithConfirmAsync(topic);
        }
    }

    private async void BulkDelete_Click(object sender, RoutedEventArgs e) => await BulkDeleteWithConfirmAsync();

    private void TopicItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: ContextUnitDto topic } anchor) return;

        var flyout = new MenuFlyout();
        ThemeSyncHelper.SetSyncTheme(flyout, true);

        var viewItem = new MenuFlyoutItem { Text = Loc.GetString("Topics_ViewWords"), Tag = topic, Icon = new FontIcon { Glyph = "\uE721" } };
        viewItem.Click += FilterByTopic_Click;

        var editItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Edit"), Tag = topic, Icon = new FontIcon { Glyph = "\uE70F" } };
        editItem.Click += EditTopic_Click;

        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = topic, Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += DeleteTopic_Click;

        flyout.Items.Add(viewItem);
        flyout.Items.Add(editItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async Task OpenTopicEditorAsync(ContextUnitDto? existingUnit)
    {
        try
        {
            TopicDto? existingTopic = existingUnit != null
                ? new TopicDto(existingUnit.Id, existingUnit.Name, existingUnit.Description, existingUnit.IconGlyph, existingUnit.ColorHex)
                : null;

            var dialog = new TopicEditorDialog(existingTopic);
            var result = await DialogHelper.ShowDialogAsync(dialog, XamlRoot);
            if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
            {
                if (existingTopic == null)
                {
                    await ViewModel.CreateTopicAsync(dialog.ResultDto);
                }
                else
                {
                    await ViewModel.UpdateTopicAsync(existingTopic.Id, dialog.ResultDto);
                }

                await RefreshTopicsAsync();
                _toastService.ShowSuccess(Loc.GetString("Msg_SavedSuccessfully"));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async Task DeleteTopicWithConfirmAsync(ContextUnitDto topic)
    {
        try
        {
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            bool confirmed = await _confirmDialogService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_Delete"),
                string.Format(Loc.GetString("Topics_DeleteConfirmMessage"), topic.Name),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteTopicAsync(topic.Id);
            await RefreshTopicsAsync();
            _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async Task BulkDeleteWithConfirmAsync()
    {
        if (_selectedTopicIds.Count == 0) return;
        try
        {
            var ids = _selectedTopicIds.ToList();
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            bool confirmed = await _confirmDialogService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_DeleteSelected"),
                string.Format(Loc.GetString("Topics_BulkDeleteConfirmMessage"), ids.Count),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteSelectedContextUnitsAsync(ids);
            _selectedTopicIds.Clear();
            IsSelectionMode = false;
            await RefreshTopicsAsync();
            _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }
}
