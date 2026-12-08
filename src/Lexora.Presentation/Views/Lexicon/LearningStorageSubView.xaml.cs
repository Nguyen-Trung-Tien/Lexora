using Lexora.Application.DTOs;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class LearningStorageSubView : UserControl
{
    public LearningStorageViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private readonly HashSet<Guid> _selectedItemIds = new();
    private bool _isSelectionMode;
    private DispatcherTimer? _searchDebounceTimer;

    public LearningStorageSubView(LearningStorageViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _confirmDialogService = App.Current.Services.GetRequiredService<IConfirmDialogService>();
        _toastService = App.Current.Services.GetRequiredService<IToastNotificationService>();

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += async (_, _) =>
        {
            await ViewModel.InitializeAsync();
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
    }

    public void OnLanguageChanged()
    {
        ViewModel.UpdateLanguageState();
        UpdateSelectionSummary();
        Bindings.Update();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(LearningStorageViewModel.IsLoading) or nameof(LearningStorageViewModel.StorageItems))
        {
            SyncCollectionState();
        }
    }

    private void SyncCollectionState()
    {
        if (ViewModel.IsLoading)
            StorageCollectionView.State = CollectionViewState.Loading;
        else if (ViewModel.StorageItems.Count > 0)
            StorageCollectionView.State = CollectionViewState.Populated;
        else if (!string.IsNullOrWhiteSpace(ViewModel.SearchQuery) || ViewModel.SelectedStatusFilter != "All")
            StorageCollectionView.State = CollectionViewState.FilteredEmpty;
        else
            StorageCollectionView.State = CollectionViewState.Empty;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        await ViewModel.SearchAsync(SearchBox.Text ?? string.Empty);
        SyncCollectionState();
    }

    private async void StatusFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string filter })
        {
            await ViewModel.ApplyFilterAsync(filter);
            SyncCollectionState();
        }
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.RefreshAllAsync();
        SyncCollectionState();
    }

    private async void StorageCollectionView_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ViewModel.RefreshAllAsync();
        SyncCollectionState();
    }

    private async void StorageCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        await ViewModel.ApplyFilterAsync("All");
        await ViewModel.SearchAsync(string.Empty);
        SyncCollectionState();
    }

    private async void PlaySelectedAudio_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null)
        {
            await ViewModel.PlayAudioAsync(ViewModel.SelectedItem.Title);
        }
    }

    private async void MarkSelectedMastered_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null)
        {
            await ViewModel.MarkAsMasteredAsync(ViewModel.SelectedItem);
            SyncCollectionState();
        }
    }

    private async void RemoveSelected_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null) await RemoveWithConfirmAsync(ViewModel.SelectedItem);
    }

    private void StorageItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: LearningStorageItemDto item } anchor) return;

        var flyout = new MenuFlyout();
        ThemeSyncHelper.SetSyncTheme(flyout, true);
        var playItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_PlayUsPronunciation"), Tag = item, Icon = new FontIcon { Glyph = "\uE767" } };
        playItem.Click += ContextPlayAudio_Click;
        var masteredItem = new MenuFlyoutItem { Text = Loc.GetString("Filter_Mastered"), Tag = item, Icon = new FontIcon { Glyph = "\uE73E" } };
        masteredItem.Click += ContextMarkMastered_Click;
        var removeItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = item, Icon = new FontIcon { Glyph = "\uE74D" } };
        removeItem.Click += ContextRemove_Click;

        flyout.Items.Add(playItem);
        flyout.Items.Add(masteredItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(removeItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private void SelectModeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isSelectionMode = SelectModeToggle.IsChecked == true;
        StorageCollectionView.SelectionMode = _isSelectionMode ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single;
        SelectionActionBar.Visibility = _isSelectionMode ? Visibility.Visible : Visibility.Collapsed;
        if (!_isSelectionMode)
        {
            _selectedItemIds.Clear();
        }
        UpdateSelectionSummary();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        _selectedItemIds.Clear();
        foreach (var item in ViewModel.StorageItems)
        {
            _selectedItemIds.Add(item.Id);
        }
        StorageCollectionView.SelectAll();
        UpdateSelectionSummary();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        _selectedItemIds.Clear();
        StorageCollectionView.ClearSelection();
        UpdateSelectionSummary();
    }

    private void StorageCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isSelectionMode) return;
        foreach (var added in e.AddedItems.OfType<LearningStorageItemDto>())
        {
            _selectedItemIds.Add(added.Id);
        }
        foreach (var removed in e.RemovedItems.OfType<LearningStorageItemDto>())
        {
            _selectedItemIds.Remove(removed.Id);
        }
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        int count = _selectedItemIds.Count;
        SelectedCountText.Text = string.Format(Loc.GetString("Selection_SelectedCount"), count);
        BulkDeleteButton.IsEnabled = count > 0;
    }

    private async void BulkDelete_Click(object sender, RoutedEventArgs e) => await BulkDeleteWithConfirmAsync();

    private async void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await ViewModel.RefreshAllAsync();
        SyncCollectionState();
    }

    private async void DeleteItemAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_isSelectionMode && _selectedItemIds.Count > 0)
        {
            args.Handled = true;
            await BulkDeleteWithConfirmAsync();
        }
        else if (ViewModel.SelectedItem != null)
        {
            args.Handled = true;
            await RemoveWithConfirmAsync(ViewModel.SelectedItem);
        }
    }

    private async Task BulkDeleteWithConfirmAsync()
    {
        if (_selectedItemIds.Count == 0) return;
        try
        {
            var ids = _selectedItemIds.ToList();
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            bool confirmed = await _confirmDialogService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_DeleteSelected"),
                string.Format(Loc.GetString("Storage_BulkDeleteConfirmMessage"), ids.Count),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteSelectedItemsAsync(ids);
            _selectedItemIds.Clear();
            SelectModeToggle.IsChecked = false;
            _isSelectionMode = false;
            StorageCollectionView.SelectionMode = ListViewSelectionMode.Single;
            SelectionActionBar.Visibility = Visibility.Collapsed;
            UpdateSelectionSummary();
            SyncCollectionState();
            _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void ContextPlayAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
            await ViewModel.PlayAudioAsync(item.Title);
    }

    private async void ContextMarkMastered_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
        {
            await ViewModel.MarkAsMasteredAsync(item);
            SyncCollectionState();
        }
    }

    private async void ContextRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
            await RemoveWithConfirmAsync(item);
    }

    private async Task RemoveWithConfirmAsync(LearningStorageItemDto item)
    {
        var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
        bool confirmed = await _confirmDialogService.ShowConfirmAsync(
            xamlRoot,
            Loc.GetString("Action_Delete"),
            string.Format(Loc.GetString("Storage_DeleteConfirmMessage"), item.Title),
            Loc.GetString("Action_Delete"),
            Loc.GetString("Action_Cancel"),
            isDanger: true);

        if (!confirmed) return;

        await ViewModel.RemoveItemAsync(item);
        SyncCollectionState();
        _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.PreviousPageAsync();
        SyncCollectionState();
    }

    private async void NextPage_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.NextPageAsync();
        SyncCollectionState();
    }

    private async void AddWordToStorage_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var vocabService = App.GetScopeProviderFor(ViewModel).GetService<Lexora.Application.Interfaces.IVocabularyService>();
            if (vocabService == null) return;

            var allWords = await vocabService.SearchWordsAsync(pageSize: 50);
            if (allWords.Count == 0)
            {
                _toastService.ShowWarning(Loc.GetString("Vocab_EmptyTitle"));
                return;
            }

            var combo = new ComboBox
            {
                ItemsSource = allWords,
                DisplayMemberPath = "Term",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                SelectedIndex = 0
            };
            var noteBox = new TextBox
            {
                PlaceholderText = Loc.GetString("Storage_Dialog_AddNotePlaceholder"),
                AcceptsReturn = true,
                MinHeight = 64
            };
            var panel = new StackPanel { Spacing = 10 };
            panel.Children.Add(combo);
            panel.Children.Add(noteBox);

            var dialog = new ContentDialog
            {
                Title = Loc.GetString("Storage_AddWord"),
                Content = panel,
                PrimaryButtonText = Loc.GetString("Action_Save"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var res = await DialogHelper.ShowDialogAsync(dialog, XamlRoot);
            if (res == ContentDialogResult.Primary && combo.SelectedItem is WordDto selectedWord)
            {
                await ViewModel.AddWordsToStorageAsync((Guid[])[selectedWord.Id], noteBox.Text);
                SyncCollectionState();
                _toastService.ShowSuccess(Loc.GetString("Storage_Toast_Added"));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void EditSelectedNote_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem == null) return;
        try
        {
            var item = ViewModel.SelectedItem;
            var noteBox = new TextBox
            {
                Text = item.Note ?? string.Empty,
                PlaceholderText = Loc.GetString("Storage_Dialog_AddNotePlaceholder"),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 96
            };

            var dialog = new ContentDialog
            {
                Title = Loc.GetString("Storage_Dialog_EditNoteTitle"),
                Content = noteBox,
                PrimaryButtonText = Loc.GetString("Action_Save"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var res = await DialogHelper.ShowDialogAsync(dialog, XamlRoot);
            if (res == ContentDialogResult.Primary)
            {
                await ViewModel.SaveNoteAsync((item.Id, noteBox.Text ?? string.Empty));
                _toastService.ShowSuccess(Loc.GetString("Msg_SavedSuccessfully"));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }
}
