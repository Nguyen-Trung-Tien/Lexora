using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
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

    private async void StorageTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tagStr } && int.TryParse(tagStr, out int tabIndex))
        {
            await ViewModel.SwitchTabAsync(tabIndex);
            SyncCollectionState();
            Bindings.Update();
        }
    }

    private async void MarkSelectedWeak_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null)
        {
            await ViewModel.UpdateStatusAsync((ViewModel.SelectedItem.Id, StorageLearningStatus.Weak));
            SyncCollectionState();
        }
    }

    private async void MarkSelectedLearning_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItem != null)
        {
            await ViewModel.UpdateStatusAsync((ViewModel.SelectedItem.Id, StorageLearningStatus.Learning));
            SyncCollectionState();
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
        var weakItem = new MenuFlyoutItem { Text = Loc.GetString("Storage_FilterWeak"), Tag = item, Icon = new FontIcon { Glyph = "\uE7BA" } };
        weakItem.Click += ContextMarkWeak_Click;
        var learningItem = new MenuFlyoutItem { Text = Loc.GetString("Storage_FilterLearning"), Tag = item, Icon = new FontIcon { Glyph = "\uE823" } };
        learningItem.Click += ContextMarkLearning_Click;
        var masteredItem = new MenuFlyoutItem { Text = Loc.GetString("Storage_FilterMastered"), Tag = item, Icon = new FontIcon { Glyph = "\uE73E" } };
        masteredItem.Click += ContextMarkMastered_Click;
        var removeItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = item, Icon = new FontIcon { Glyph = "\uE74D" } };
        removeItem.Click += ContextRemove_Click;

        flyout.Items.Add(playItem);
        flyout.Items.Add(weakItem);
        flyout.Items.Add(learningItem);
        flyout.Items.Add(masteredItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(removeItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async void ContextMarkWeak_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
        {
            await ViewModel.UpdateStatusAsync((item.Id, StorageLearningStatus.Weak));
            SyncCollectionState();
        }
    }

    private async void ContextMarkLearning_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: LearningStorageItemDto item })
        {
            await ViewModel.UpdateStatusAsync((item.Id, StorageLearningStatus.Learning));
            SyncCollectionState();
        }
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

    private async void AddToStorage_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.IsGrammarTabSelected)
        {
            await ShowAddGrammarsDialogAsync();
        }
        else
        {
            await ShowAddWordsDialogAsync();
        }
    }

    private async Task ShowAddWordsDialogAsync()
    {
        try
        {
            var scopeProvider = App.GetScopeProviderFor(ViewModel);
            var vocabService = scopeProvider.GetService<IVocabularyService>();
            var storageService = scopeProvider.GetService<ILearningStorageService>();
            if (vocabService == null || storageService == null) return;

            var storedIds = (await storageService.GetStoredWordIdsAsync()).ToHashSet();
            var allWords = (await vocabService.SearchWordsAsync(pageSize: 300))
                .Where(w => !storedIds.Contains(w.Id))
                .ToList();

            if (allWords.Count == 0)
            {
                _toastService.ShowWarning(Loc.GetString("Storage_Dialog_AllItemsAlreadyAdded"));
                return;
            }

            var searchBox = new TextBox { PlaceholderText = Loc.GetString("Storage_Dialog_AddVocabPlaceholder") };
            var listView = new ListView
            {
                ItemsSource = allWords,
                DisplayMemberPath = "Term",
                SelectionMode = ListViewSelectionMode.Multiple,
                MaxHeight = 280
            };
            searchBox.TextChanged += (_, _) =>
            {
                var q = searchBox.Text?.Trim() ?? string.Empty;
                listView.ItemsSource = string.IsNullOrEmpty(q)
                    ? allWords
                    : allWords.Where(w => w.Term.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || w.PrimaryDefinition.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            };

            var selectAllBtn = new Button { Content = Loc.GetString("Storage_Dialog_SelectAll"), Style = (Style)Microsoft.UI.Xaml.Application.Current.Resources["LexoraCompactButtonStyle"] };
            selectAllBtn.Click += (_, _) => listView.SelectAll();
            var clearBtn = new Button { Content = Loc.GetString("Storage_Dialog_DeselectAll"), Style = (Style)Microsoft.UI.Xaml.Application.Current.Resources["LexoraCompactButtonStyle"] };
            clearBtn.Click += (_, _) => listView.SelectedItems.Clear();

            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            bar.Children.Add(selectAllBtn);
            bar.Children.Add(clearBtn);

            var noteBox = new TextBox
            {
                PlaceholderText = Loc.GetString("Storage_Dialog_AddNotePlaceholder"),
                AcceptsReturn = true,
                MinHeight = 56
            };

            var panel = new StackPanel { Spacing = 10, MinWidth = 400 };
            panel.Children.Add(searchBox);
            panel.Children.Add(bar);
            panel.Children.Add(listView);
            panel.Children.Add(noteBox);

            var dialog = new ContentDialog
            {
                Title = Loc.GetString("Storage_Dialog_AddMultipleVocabTitle"),
                Content = panel,
                PrimaryButtonText = Loc.GetString("Action_Save"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var res = await DialogHelper.ShowDialogAsync(dialog, XamlRoot);
            if (res == ContentDialogResult.Primary)
            {
                var selectedIds = listView.SelectedItems.OfType<WordDto>().Select(w => w.Id).ToArray();
                if (selectedIds.Length > 0)
                {
                    int added = await ViewModel.AddWordsToStorageAsync(selectedIds, noteBox.Text);
                    SyncCollectionState();
                    _toastService.ShowSuccess(string.Format(Loc.GetString("Storage_Toast_BulkAddedVocab"), added));
                }
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async Task ShowAddGrammarsDialogAsync()
    {
        try
        {
            var scopeProvider = App.GetScopeProviderFor(ViewModel);
            var grammarService = scopeProvider.GetService<IGrammarService>();
            var storageService = scopeProvider.GetService<ILearningStorageService>();
            if (grammarService == null || storageService == null) return;

            var storedIds = (await storageService.GetStoredGrammarRuleIdsAsync()).ToHashSet();
            var allRules = (await grammarService.GetAllRulesAsync())
                .Where(g => !storedIds.Contains(g.Id))
                .ToList();

            if (allRules.Count == 0)
            {
                _toastService.ShowWarning(Loc.GetString("Storage_Dialog_AllItemsAlreadyAdded"));
                return;
            }

            var searchBox = new TextBox { PlaceholderText = Loc.GetString("Storage_Dialog_AddGrammarPlaceholder") };
            var listView = new ListView
            {
                ItemsSource = allRules,
                DisplayMemberPath = "Title",
                SelectionMode = ListViewSelectionMode.Multiple,
                MaxHeight = 280
            };
            searchBox.TextChanged += (_, _) =>
            {
                var q = searchBox.Text?.Trim() ?? string.Empty;
                listView.ItemsSource = string.IsNullOrEmpty(q)
                    ? allRules
                    : allRules.Where(g => g.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || (g.Structure?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
            };

            var selectAllBtn = new Button { Content = Loc.GetString("Storage_Dialog_SelectAll"), Style = (Style)Microsoft.UI.Xaml.Application.Current.Resources["LexoraCompactButtonStyle"] };
            selectAllBtn.Click += (_, _) => listView.SelectAll();
            var clearBtn = new Button { Content = Loc.GetString("Storage_Dialog_DeselectAll"), Style = (Style)Microsoft.UI.Xaml.Application.Current.Resources["LexoraCompactButtonStyle"] };
            clearBtn.Click += (_, _) => listView.SelectedItems.Clear();

            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            bar.Children.Add(selectAllBtn);
            bar.Children.Add(clearBtn);

            var noteBox = new TextBox
            {
                PlaceholderText = Loc.GetString("Storage_Dialog_AddNotePlaceholder"),
                AcceptsReturn = true,
                MinHeight = 56
            };

            var panel = new StackPanel { Spacing = 10, MinWidth = 400 };
            panel.Children.Add(searchBox);
            panel.Children.Add(bar);
            panel.Children.Add(listView);
            panel.Children.Add(noteBox);

            var dialog = new ContentDialog
            {
                Title = Loc.GetString("Storage_Dialog_AddMultipleGrammarTitle"),
                Content = panel,
                PrimaryButtonText = Loc.GetString("Action_Save"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Primary
            };

            var res = await DialogHelper.ShowDialogAsync(dialog, XamlRoot);
            if (res == ContentDialogResult.Primary)
            {
                var selectedIds = listView.SelectedItems.OfType<GrammarRuleDto>().Select(g => g.Id).ToArray();
                if (selectedIds.Length > 0)
                {
                    int added = await ViewModel.AddGrammarsToStorageAsync(selectedIds, noteBox.Text);
                    SyncCollectionState();
                    _toastService.ShowSuccess(string.Format(Loc.GetString("Storage_Toast_BulkAddedGrammar"), added));
                }
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void StartPractice_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.StartPracticeAsync();
            if (!ViewModel.IsPracticeActive || ViewModel.CurrentQuestion == null)
            {
                _toastService.ShowWarning(Loc.GetString("Storage_Practice_NoQuestions"));
                return;
            }

            while (ViewModel.IsPracticeActive && !ViewModel.IsPracticeCompleted && ViewModel.CurrentQuestion != null)
            {
                var q = ViewModel.CurrentQuestion;
                var panel = new StackPanel { Spacing = 12, MinWidth = 420 };
                panel.Children.Add(new TextBlock
                {
                    Text = ViewModel.PracticeProgressText,
                    Style = (Style)Microsoft.UI.Xaml.Application.Current.Resources["LexoraCaptionTextStyle"]
                });
                panel.Children.Add(new TextBlock
                {
                    Text = q.Prompt,
                    FontSize = 18,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                });
                if (!string.IsNullOrWhiteSpace(q.SubPrompt))
                {
                    panel.Children.Add(new TextBlock
                    {
                        Text = q.SubPrompt,
                        Style = (Style)Microsoft.UI.Xaml.Application.Current.Resources["LexoraCaptionTextStyle"],
                        TextWrapping = TextWrapping.Wrap
                    });
                }

                var optionsList = new RadioButtons();
                foreach (var opt in q.Options)
                {
                    optionsList.Items.Add(opt);
                }
                optionsList.SelectionChanged += (_, _) =>
                {
                    if (optionsList.SelectedItem is string ans)
                    {
                        ViewModel.SelectPracticeAnswer(ans);
                    }
                };
                panel.Children.Add(optionsList);

                var dialog = new ContentDialog
                {
                    Title = Loc.GetString("Storage_Practice_Title"),
                    Content = panel,
                    PrimaryButtonText = Loc.GetString("Storage_Practice_Submit"),
                    CloseButtonText = Loc.GetString("Action_Cancel"),
                    DefaultButton = ContentDialogButton.Primary
                };

                var res = await DialogHelper.ShowDialogAsync(dialog, XamlRoot);
                if (res != ContentDialogResult.Primary)
                {
                    ViewModel.ClosePractice();
                    return;
                }

                if (!ViewModel.HasSelectedPracticeAnswer)
                {
                    continue;
                }

                ViewModel.SubmitPracticeAnswer();
                if (ViewModel.IsCurrentAnswerCorrect)
                {
                    _toastService.ShowSuccess(Loc.GetString("Common_Success"));
                }
                else
                {
                    _toastService.ShowWarning(q.CorrectAnswer);
                }

                await ViewModel.NextPracticeQuestionAsync();
            }

            if (ViewModel.IsPracticeCompleted)
            {
                _toastService.ShowSuccess(ViewModel.PracticeResultSummaryText, Loc.GetString("Storage_Practice_ResultTitle"));
                ViewModel.ClosePractice();
                SyncCollectionState();
            }
        }
        catch (Exception ex)
        {
            ViewModel.ClosePractice();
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
