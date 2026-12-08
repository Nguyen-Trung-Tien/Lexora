using System.IO;
using Lexora.Application.DTOs;
using Lexora.Application.DTOs.Common;
using Lexora.Application.Interfaces;
using Lexora.Application.Interfaces.Security;
using Lexora.Domain.Common;
using Lexora.Domain.Enums;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Vocabulary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class DictionarySubView : UserControl
{
    public VocabularyViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private readonly INavigationService _navigationService;
    private readonly ILearningStorageService? _storageService;
    private readonly IBackgroundTaskCoordinator? _taskCoordinator;
    private readonly IFileSystemGuard? _fileSystemGuard;
    private readonly HashSet<Guid> _selectedWordIds = new();
    private bool _isSelectionMode;
    private DispatcherTimer? _searchDebounceTimer;
    private bool _isInitializingFilters;
    private bool _isCompactShowingDetail;

    public DictionarySubView(VocabularyViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _confirmDialogService = App.Current.Services.GetRequiredService<IConfirmDialogService>();
        _toastService = App.Current.Services.GetRequiredService<IToastNotificationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();
        _storageService = App.GetScopeProviderFor(viewModel).GetService<ILearningStorageService>();
        _taskCoordinator = App.Current.Services.GetService<IBackgroundTaskCoordinator>();
        _fileSystemGuard = App.Current.Services.GetService<IFileSystemGuard>();

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        SizeChanged += (_, e) => UpdateCompactPaneState(e.NewSize.Width);
        Loaded += async (_, _) =>
        {
            PopulateFilterCombos();
            SyncTopicFilterBanner();
            UpdateCompactPaneState(ActualWidth);
            if (ViewModel.Words.Count == 0 && ViewModel.LoadError == null)
            {
                await ViewModel.InitializeAsync();
            }
        };
    }

    public void Cleanup()
    {
        if (_searchDebounceTimer != null)
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Tick -= SearchDebounceTimer_Tick;
            _searchDebounceTimer = null;
        }
    }

    public void OnLanguageChanged()
    {
        PopulateFilterCombos();
        SyncTopicFilterBanner();
        UpdateSelectionSummary();
        Bindings.Update();
    }

    public void SyncTopicFilterBanner()
    {
        if (ViewModel.SelectedTopicId is { } topicId && topicId != Guid.Empty)
        {
            var topic = ViewModel.AvailableTopics.FirstOrDefault(t => t.Id == topicId);
            var topicName = topic?.Name ?? ViewModel.ContextUnits.FirstOrDefault(u => u.Id == topicId)?.Name ?? string.Empty;
            TopicFilterBannerText.Text = string.Format(Loc.GetString("Vocab_FilteringByTopic"), topicName);
            TopicFilterBanner.Visibility = Visibility.Visible;
        }
        else
        {
            TopicFilterBanner.Visibility = Visibility.Collapsed;
        }
    }

    private async void ClearTopicFilter_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectedTopicId = null;
        SyncTopicFilterBanner();
        await ViewModel.LoadWordsAsync();
    }

    private void PopulateFilterCombos()
    {
        _isInitializingFilters = true;
        try
        {
            CefrFilterCombo.ItemsSource = Enum.GetValues<CefrLevel>().ToList();
            CefrFilterCombo.SelectedItem = ViewModel.SelectedLevel ?? CefrLevel.None;

            var posItems = new List<object> { Loc.GetString("Filter_All") };
            foreach (var p in Enum.GetValues<PartOfSpeech>())
            {
                posItems.Add(p);
            }
            PosFilterCombo.ItemsSource = posItems;
            PosFilterCombo.SelectedIndex = ViewModel.SelectedPartOfSpeech.HasValue
                ? posItems.IndexOf(ViewModel.SelectedPartOfSpeech.Value)
                : 0;

            ExamTagFilterCombo.ItemsSource = ViewModel.AvailableExamTags;
        }
        finally
        {
            _isInitializingFilters = false;
        }
    }

    private void UpdateCompactPaneState(double width)
    {
        bool isCompact = width > 0 && width < 900;
        if (!isCompact)
        {
            MasterPane.Visibility = Visibility.Visible;
            DetailPane.Visibility = Visibility.Visible;
            CompactBackButton.Visibility = Visibility.Collapsed;
            Grid.SetColumn(DetailPane, 1);
            return;
        }

        if (_isCompactShowingDetail && ViewModel.SelectedWord != null)
        {
            MasterPane.Visibility = Visibility.Collapsed;
            DetailPane.Visibility = Visibility.Visible;
            Grid.SetColumn(DetailPane, 0);
            CompactBackButton.Visibility = Visibility.Visible;
        }
        else
        {
            MasterPane.Visibility = Visibility.Visible;
            DetailPane.Visibility = Visibility.Collapsed;
            CompactBackButton.Visibility = Visibility.Collapsed;
        }
    }

    private void CompactBackButton_Click(object sender, RoutedEventArgs e)
    {
        _isCompactShowingDetail = false;
        UpdateCompactPaneState(ActualWidth);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_searchDebounceTimer == null) return;
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        await ViewModel.ApplySearchTermAsync(SearchBox.Text ?? string.Empty);
    }

    private async void QuickFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string filter })
        {
            await ViewModel.SelectQuickFilterAsync(filter);
        }
    }

    private async void CefrFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        ViewModel.SelectedLevel = CefrFilterCombo.SelectedItem is CefrLevel lvl && lvl != CefrLevel.None ? lvl : null;
        await ViewModel.LoadWordsAsync();
    }

    private async void PosFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        ViewModel.SelectedPartOfSpeech = PosFilterCombo.SelectedItem is PartOfSpeech pos ? pos : null;
        await ViewModel.LoadWordsAsync();
    }

    private async void ExamTagFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        // ExamTag filter is applied via ExamType if mapped, or triggers refresh
        await ViewModel.LoadWordsAsync();
    }

    private void WordsCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isSelectionMode)
        {
            foreach (var added in e.AddedItems.OfType<WordDto>())
            {
                _selectedWordIds.Add(added.Id);
            }
            foreach (var removed in e.RemovedItems.OfType<WordDto>())
            {
                _selectedWordIds.Remove(removed.Id);
            }
            UpdateSelectionSummary();
            return;
        }

        if (ViewModel.SelectedWord != null && DetailContentScroll != null)
        {
            DetailContentScroll.ChangeView(null, 0, null, disableAnimation: true);
            var visual = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(DetailContentScroll);
            visual.Opacity = 0.82f;
            Motion.CompositionMotion.AnimateOpacity(DetailContentScroll, 1.0f, Motion.MotionTokens.FastMs);
        }

        if (ActualWidth > 0 && ActualWidth < 900 && ViewModel.SelectedWord != null)
        {
            _isCompactShowingDetail = true;
            UpdateCompactPaneState(ActualWidth);
        }
    }

    private void SelectModeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isSelectionMode = SelectModeToggle.IsChecked == true;
        WordsCollectionView.SelectionMode = _isSelectionMode ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single;
        SelectionActionBar.Visibility = _isSelectionMode ? Visibility.Visible : Visibility.Collapsed;
        if (!_isSelectionMode)
        {
            _selectedWordIds.Clear();
        }
        UpdateSelectionSummary();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        _selectedWordIds.Clear();
        foreach (var word in ViewModel.Words)
        {
            _selectedWordIds.Add(word.Id);
        }
        WordsCollectionView.SelectAll();
        UpdateSelectionSummary();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        _selectedWordIds.Clear();
        WordsCollectionView.ClearSelection();
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        int count = _selectedWordIds.Count;
        SelectedCountText.Text = string.Format(Loc.GetString("Selection_SelectedCount"), count);
        bool hasSelection = count > 0;
        AssignTopicSelectedButton.IsEnabled = hasSelection;
        MoveToStorageSelectedButton.IsEnabled = hasSelection;
        ExportSelectedButton.IsEnabled = hasSelection;
        BulkDeleteButton.IsEnabled = hasSelection;
    }

    private async void WordsCollectionView_RetryRequested(object sender, RoutedEventArgs e) => await ViewModel.LoadWordsAsync();

    private async void WordsCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        ViewModel.ResetFilters();
        PopulateFilterCombos();
        await ViewModel.LoadWordsAsync();
    }

    private async void WordsCollectionView_EmptyActionRequested(object sender, RoutedEventArgs e) => await OpenWordEditorAsync(null);

    private async void NewWordAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await OpenWordEditorAsync(null);
    }

    private async void EditWordAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (ViewModel.SelectedWord == null) return;
        args.Handled = true;
        await OpenWordEditorAsync(ViewModel.SelectedWord);
    }

    private async void DeleteWordAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_isSelectionMode && _selectedWordIds.Count > 0)
        {
            args.Handled = true;
            await BulkDeleteWithConfirmAsync();
        }
        else if (ViewModel.SelectedWord != null)
        {
            args.Handled = true;
            await DeleteWordWithConfirmAsync(ViewModel.SelectedWord);
        }
    }

    private async void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await ViewModel.LoadWordsAsync();
    }

    private async void AddWord_Click(object sender, RoutedEventArgs e) => await OpenWordEditorAsync(null);

    private async void EditSelectedWord_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null) await OpenWordEditorAsync(ViewModel.SelectedWord);
    }

    private async void DeleteSelectedWord_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null) await DeleteWordWithConfirmAsync(ViewModel.SelectedWord);
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await ViewModel.LoadWordsAsync();

    private async void SmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            var dialog = new SmartImportDialog(format => ViewModel.GetSampleTemplate(format));
            await DialogHelper.ShowDialogAsync(dialog, xamlRoot);
            if (dialog.WasCommitted)
            {
                await ViewModel.LoadWordsAsync();
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void ExportCsv_Click(object sender, RoutedEventArgs e)
        => await ExportDictionaryAsync("csv", "CSV Vocabulary File", ".csv");

    private async void ExportJson_Click(object sender, RoutedEventArgs e)
        => await ExportDictionaryAsync("json", "JSON Vocabulary File", ".json");

    private async void ExportAnkiTsv_Click(object sender, RoutedEventArgs e)
        => await ExportDictionaryAsync("tsv", "Anki Flashcard Deck (.tsv)", ".tsv");

    private async void ExportSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedWordIds.Count == 0) return;
        await ExportDictionaryAsync("csv", "CSV Selected Vocabulary", ".csv", _selectedWordIds.ToList());
    }

    private async Task ExportDictionaryAsync(string formatKey, string fileTypeLabel, string extension, IReadOnlyList<Guid>? wordIds = null)
    {
        try
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"lexora_vocabulary_{DateTime.Now:yyyyMMdd_HHmm}"
            };
            picker.FileTypeChoices.Add(fileTypeLabel, new List<string> { extension });

            if (App.Current.MainWindow != null)
            {
                InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.Current.MainWindow));
            }

            var file = await picker.PickSaveFileAsync();
            if (file == null) return;

            var dir = Path.GetDirectoryName(file.Path);
            if (_fileSystemGuard != null && !string.IsNullOrWhiteSpace(dir))
            {
                var dirCheck = _fileSystemGuard.ValidateDirectoryWriteAccess(dir);
                if (dirCheck.IsFailure)
                {
                    var errLocalizer = App.Current.Services.GetService<IErrorMessageLocalizer>();
                    _toastService.ShowError(errLocalizer?.GetLocalizedMessage(dirCheck.Error) ?? dirCheck.Error.Detail ?? dirCheck.Error.Code);
                    return;
                }
            }

            async Task<Result<string, AppError>> RunExportAsync(IProgress<BackgroundTaskProgress>? taskProgress, CancellationToken ct)
            {
                ct.ThrowIfCancellationRequested();
                taskProgress?.Report(new BackgroundTaskProgress(Guid.Empty, Loc.GetString("Vocab_Export"), BackgroundTaskState.Running, 20));

                var adapterProgress = new Progress<ProgressReport>(r =>
                {
                    double pct = r.Total > 0 ? Math.Clamp(r.Current * 100.0 / r.Total, 0, 95) : 50;
                    taskProgress?.Report(new BackgroundTaskProgress(Guid.Empty, Loc.GetString("Vocab_Export"), BackgroundTaskState.Running, pct));
                });

                string content = formatKey switch
                {
                    "json" => await ViewModel.ExportToJsonAsync(wordIds, adapterProgress),
                    "tsv" => await ViewModel.ExportToAnkiTsvAsync(wordIds, adapterProgress),
                    _ => await ViewModel.ExportToCsvAsync(wordIds, adapterProgress)
                };

                ct.ThrowIfCancellationRequested();
                await File.WriteAllTextAsync(file.Path, content, ct);
                taskProgress?.Report(new BackgroundTaskProgress(Guid.Empty, Loc.GetString("Vocab_Export"), BackgroundTaskState.Running, 100));
                return Result<string, AppError>.Success(file.Path);
            }

            if (_taskCoordinator != null)
            {
                var result = await _taskCoordinator.RunTrackedAsync(Loc.GetString("Vocab_Export"), RunExportAsync);
                if (result.IsSuccess)
                {
                    _toastService.ShowSuccess(Loc.GetString("Msg_ExportSuccess"));
                }
                else if (result.Error.Code != ErrorCodes.InternalTaskCancelled)
                {
                    var errLocalizer = App.Current.Services.GetService<IErrorMessageLocalizer>();
                    _toastService.ShowError(errLocalizer?.GetLocalizedMessage(result.Error) ?? result.Error.Detail ?? result.Error.Code);
                }
            }
            else
            {
                var result = await RunExportAsync(null, CancellationToken.None);
                if (result.IsSuccess)
                {
                    _toastService.ShowSuccess(Loc.GetString("Msg_ExportSuccess"));
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled by user via ProgressBanner
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void AssignTopicSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedWordIds.Count == 0) return;
        await OpenAssignTopicDialogAsync(_selectedWordIds.ToList());
    }

    private async void MoveToStorageSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedWordIds.Count == 0 || _storageService == null) return;
        try
        {
            foreach (var id in _selectedWordIds.ToList())
            {
                await _storageService.MoveWordToStorageAsync(id, StorageAdditionReason.Manual, note: null);
            }
            _toastService.ShowSuccess(Loc.GetString("Storage_AddedSuccess"));
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void BulkDelete_Click(object sender, RoutedEventArgs e) => await BulkDeleteWithConfirmAsync();

    private async Task BulkDeleteWithConfirmAsync()
    {
        if (_selectedWordIds.Count == 0) return;
        try
        {
            var ids = _selectedWordIds.ToList();
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            bool confirmed = await _confirmDialogService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_DeleteSelected"),
                string.Format(Loc.GetString("Vocab_BulkDeleteConfirmMessage"), ids.Count),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteSelectedWordsAsync(ids);
            _selectedWordIds.Clear();
            SelectModeToggle.IsChecked = false;
            _isSelectionMode = false;
            WordsCollectionView.SelectionMode = ListViewSelectionMode.Single;
            SelectionActionBar.Visibility = Visibility.Collapsed;
            UpdateSelectionSummary();
            _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async Task OpenAssignTopicDialogAsync(IReadOnlyList<Guid> wordIds)
    {
        try
        {
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            var dialog = new AssignTopicDialog(ViewModel.AvailableTopics, wordIds.Count);
            var result = await DialogHelper.ShowDialogAsync(dialog, xamlRoot);
            if (result == ContentDialogResult.Primary && dialog.SelectedTopicId is { } topicId && topicId != Guid.Empty)
            {
                await ViewModel.AssignWordsToTopicAsync(topicId, wordIds);
                _toastService.ShowSuccess(Loc.GetString("Msg_SavedSuccessfully"));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void PlayUk_Click(object sender, RoutedEventArgs e) => await ViewModel.PlayPronunciationAsync("UK");
    private async void PlayUs_Click(object sender, RoutedEventArgs e) => await ViewModel.PlayPronunciationAsync("US");

    private async void AddToStorage_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null || _storageService == null) return;
        try
        {
            await _storageService.MoveWordToStorageAsync(ViewModel.SelectedWord.Id, StorageAdditionReason.Manual, note: null);
            _toastService.ShowSuccess(Loc.GetString("Storage_AddedSuccess"));
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private void SendToReview_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        _navigationService.Navigate(typeof(ReviewPage), new List<Guid> { ViewModel.SelectedWord.Id });
    }

    private void WordItem_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: WordDto word } anchor) return;

        var flyout = new MenuFlyout();
        ThemeSyncHelper.SetSyncTheme(flyout, true);
        var editItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Edit"), Tag = word, Icon = new FontIcon { Glyph = "\uE70F" } };
        editItem.Click += ContextEdit_Click;
        var assignTopicItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_AssignTopic"), Tag = word, Icon = new FontIcon { Glyph = "\uE8EC" } };
        assignTopicItem.Click += ContextAssignTopic_Click;
        var storageItem = new MenuFlyoutItem { Text = Loc.GetString("Storage_AddWord"), Tag = word, Icon = new FontIcon { Glyph = "\uE728" } };
        storageItem.Click += ContextMoveToStorage_Click;
        var ukItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_PlayUkPronunciation"), Tag = word, Icon = new FontIcon { Glyph = "\uE767" } };
        ukItem.Click += ContextPlayUk_Click;
        var usItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_PlayUsPronunciation"), Tag = word, Icon = new FontIcon { Glyph = "\uE767" } };
        usItem.Click += ContextPlayUs_Click;
        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = word, Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += ContextDelete_Click;

        flyout.Items.Add(editItem);
        flyout.Items.Add(assignTopicItem);
        flyout.Items.Add(storageItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(ukItem);
        flyout.Items.Add(usItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async void ContextAssignTopic_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: WordDto w }) await OpenAssignTopicDialogAsync((Guid[])[w.Id]);
    }

    private async void ContextMoveToStorage_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: WordDto w } && _storageService != null)
        {
            await _storageService.MoveWordToStorageAsync(w.Id, StorageAdditionReason.Manual, note: null);
            _toastService.ShowSuccess(Loc.GetString("Storage_AddedSuccess"));
        }
    }

    private async void ContextEdit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: WordDto w }) await OpenWordEditorAsync(w);
    }

    private async void ContextPlayUk_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: WordDto w })
        {
            ViewModel.SelectedWord = w;
            await ViewModel.PlayPronunciationAsync("UK");
        }
    }

    private async void ContextPlayUs_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: WordDto w })
        {
            ViewModel.SelectedWord = w;
            await ViewModel.PlayPronunciationAsync("US");
        }
    }

    private async void ContextDelete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: WordDto w }) await DeleteWordWithConfirmAsync(w);
    }

    private async void PrevPage_Click(object sender, RoutedEventArgs e) => await ViewModel.PreviousPageAsync();
    private async void NextPage_Click(object sender, RoutedEventArgs e) => await ViewModel.NextPageAsync();

    private async Task OpenWordEditorAsync(WordDto? existingWord)
    {
        try
        {
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var dialog = new WordEditorDialog(
                existingWord,
                ViewModel.AvailableTopics,
                ViewModel.AvailableExamTags,
                ViewModel.SelectedTopicId)
            {
                XamlRoot = xamlRoot
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
            {
                await ViewModel.SaveWordAsync(dialog.ResultDto);
                _toastService.ShowSuccess(Loc.GetString("Msg_SavedSuccessfully"));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async Task DeleteWordWithConfirmAsync(WordDto word)
    {
        try
        {
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            bool confirmed = await _confirmDialogService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_Delete"),
                string.Format(Loc.GetString("Vocab_DeleteConfirmMessage"), word.Term),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteWordAsync(word.Id);
            _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
            if (_isCompactShowingDetail)
            {
                _isCompactShowingDetail = false;
                UpdateCompactPaneState(ActualWidth);
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }
}
