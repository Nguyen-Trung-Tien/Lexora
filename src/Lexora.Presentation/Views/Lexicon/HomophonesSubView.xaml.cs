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
using Lexora.Presentation.Views.Homophones;
using Lexora.Presentation.Views.Vocabulary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class HomophonesSubView : UserControl
{
    public HomophonesViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private readonly INavigationService _navigationService;
    private readonly IVocabularyService _vocabService;
    private readonly ILearningStorageService _storageService;
    private readonly IBackgroundTaskCoordinator? _taskCoordinator;
    private readonly IFileSystemGuard? _fileSystemGuard;
    private readonly HashSet<Guid> _selectedGroupIds = new();
    private bool _isSelectionMode;
    private bool _isInitializingFilters;
    private DispatcherTimer? _searchDebounceTimer;
    private CancellationTokenSource? _viewCts;

    public HomophonesSubView(HomophonesViewModel viewModel)
    {
        ViewModel = viewModel;
        Loc = App.Current.Services.GetRequiredService<ILocalizationService>();
        _confirmDialogService = App.Current.Services.GetRequiredService<IConfirmDialogService>();
        _toastService = App.Current.Services.GetRequiredService<IToastNotificationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();
        var scopeProvider = App.GetScopeProviderFor(viewModel);
        _vocabService = scopeProvider.GetRequiredService<IVocabularyService>();
        _storageService = scopeProvider.GetRequiredService<ILearningStorageService>();
        _taskCoordinator = App.Current.Services.GetService<IBackgroundTaskCoordinator>();
        _fileSystemGuard = App.Current.Services.GetService<IFileSystemGuard>();

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += OnSubViewLoaded;
        Unloaded += OnSubViewUnloaded;
    }

    private async void OnSubViewLoaded(object sender, RoutedEventArgs e)
    {
        PopulateFilterCombos();
        _viewCts?.Cancel();
        _viewCts?.Dispose();
        _viewCts = new CancellationTokenSource();
        await ViewModel.LoadGroupsAsync(_viewCts.Token);
        SyncCollectionState();
    }

    private void OnSubViewUnloaded(object sender, RoutedEventArgs e) => Cleanup();

    private sealed record HomophoneTypeOption(HomophoneType? Value, string Label);
    private sealed record HomophoneLevelOption(CefrLevel? Value, string Label);

    private void PopulateFilterCombos()
    {
        _isInitializingFilters = true;
        try
        {
            var typeOptions = new List<HomophoneTypeOption>
            {
                new(null, Loc.GetString("Homophones_FilterAllTypes")),
                new(HomophoneType.ExactHomophone, Loc.GetString("Homophones_TypeExact")),
                new(HomophoneType.NearHomophone, Loc.GetString("Homophones_TypeNear")),
                new(HomophoneType.MinimalPair, Loc.GetString("Homophones_TypePair"))
            };
            TypeFilterCombo.ItemsSource = typeOptions;
            TypeFilterCombo.DisplayMemberPath = nameof(HomophoneTypeOption.Label);
            TypeFilterCombo.SelectedItem = typeOptions.FirstOrDefault(x => x.Value == ViewModel.SelectedTypeFilter) ?? typeOptions[0];

            var levelOptions = new List<HomophoneLevelOption> { new(null, Loc.GetString("Filter_All")) };
            foreach (var lvl in Enum.GetValues<CefrLevel>().Where(l => l != CefrLevel.None))
            {
                levelOptions.Add(new(lvl, lvl.ToString()));
            }
            LevelFilterCombo.ItemsSource = levelOptions;
            LevelFilterCombo.DisplayMemberPath = nameof(HomophoneLevelOption.Label);
            LevelFilterCombo.SelectedItem = levelOptions.FirstOrDefault(x => x.Value == ViewModel.SelectedLevelFilter) ?? levelOptions[0];
        }
        finally
        {
            _isInitializingFilters = false;
        }
    }

    public void Cleanup()
    {
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        Loaded -= OnSubViewLoaded;
        Unloaded -= OnSubViewUnloaded;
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
        PopulateFilterCombos();
        UpdateSelectionSummary();
        Bindings.Update();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(HomophonesViewModel.IsLoading) or nameof(HomophonesViewModel.Groups))
        {
            SyncCollectionState();
        }
    }

    private void SyncCollectionState()
    {
        if (ViewModel.IsLoading)
            HomophonesCollectionView.State = CollectionViewState.Loading;
        else if (ViewModel.Groups.Count > 0)
            HomophonesCollectionView.State = CollectionViewState.Populated;
        else if (!string.IsNullOrWhiteSpace(ViewModel.SearchQuery))
            HomophonesCollectionView.State = CollectionViewState.FilteredEmpty;
        else
            HomophonesCollectionView.State = CollectionViewState.Empty;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchDebounceTimer?.Stop();
        _searchDebounceTimer?.Start();
    }

    private async void SearchDebounceTimer_Tick(object? sender, object e)
    {
        _searchDebounceTimer?.Stop();
        ViewModel.SearchQuery = SearchBox.Text ?? string.Empty;
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void HomophonesCollectionView_RetryRequested(object sender, RoutedEventArgs e)
    {
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private void TypeFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        ViewModel.SelectedTypeFilter = TypeFilterCombo.SelectedItem is HomophoneTypeOption opt ? opt.Value : null;
    }

    private void LevelFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializingFilters) return;
        ViewModel.SelectedLevelFilter = LevelFilterCombo.SelectedItem is HomophoneLevelOption opt ? opt.Value : null;
    }

    private async void HomophonesCollectionView_ResetFiltersRequested(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        ViewModel.SearchQuery = string.Empty;
        ViewModel.SelectedTypeFilter = null;
        ViewModel.SelectedLevelFilter = null;
        PopulateFilterCombos();
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private void PrevPage_Click(object sender, RoutedEventArgs e) => ViewModel.PreviousPage();
    private void NextPage_Click(object sender, RoutedEventArgs e) => ViewModel.NextPage();

    private async void PlayItemAudio_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string term })
        {
            await ViewModel.PlayAudioAsync(term, _viewCts?.Token ?? CancellationToken.None);
        }
    }

    private void ViewInVocab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string term } && !string.IsNullOrWhiteSpace(term))
        {
            _navigationService.NavigateTo(HubRoutes.Lexicon, LexiconSubTabs.Dictionary, term);
        }
    }

    private async void SaveToStorage_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string term } || string.IsNullOrWhiteSpace(term)) return;
        try
        {
            var words = await _vocabService.SearchWordsAsync(search: term, pageSize: 5);
            var matched = words.FirstOrDefault(w => w.Term.Equals(term, StringComparison.OrdinalIgnoreCase)) ?? words.FirstOrDefault();
            if (matched != null)
            {
                await _storageService.MoveWordToStorageAsync(matched.Id, StorageAdditionReason.Manual, "Added from Homophones");
                _toastService.ShowSuccess(string.Format(Loc.GetString("Homophones_SavedToStorageSuccess"), term), Loc.GetString("Common_Success"));
            }
            else
            {
                _toastService.ShowWarning(Loc.GetString("Vocab_EmptyTitle"), Loc.GetString("Common_Warning"));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private void HomophoneGroup_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: HomophoneGroupDto group } anchor) return;

        var flyout = new MenuFlyout();
        ThemeSyncHelper.SetSyncTheme(flyout, true);
        var editItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Edit"), Tag = group, Icon = new FontIcon { Glyph = "\uE70F" } };
        editItem.Click += ContextEdit_Click;
        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = group, Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += ContextDelete_Click;
        flyout.Items.Add(editItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async void ContextEdit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: HomophoneGroupDto group })
        {
            await OpenGroupEditorAsync(group);
        }
    }

    private async void ContextDelete_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: HomophoneGroupDto group })
        {
            await DeleteSingleGroupWithConfirmAsync(group);
        }
    }

    private async void HomophonesCollectionView_EmptyActionRequested(object sender, RoutedEventArgs e) => await OpenGroupEditorAsync(null);
    private async void AddGroup_Click(object sender, RoutedEventArgs e) => await OpenGroupEditorAsync(null);

    private async void EditSelectedGroup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedGroup != null) await OpenGroupEditorAsync(ViewModel.SelectedGroup);
    }

    private async void DeleteSelectedGroup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedGroup != null) await DeleteSingleGroupWithConfirmAsync(ViewModel.SelectedGroup);
    }

    private async void NewGroupAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await OpenGroupEditorAsync(null);
    }

    private async void RefreshAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
    }

    private async void DeleteGroupAccelerator_Invoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (_isSelectionMode && _selectedGroupIds.Count > 0)
        {
            args.Handled = true;
            await BulkDeleteWithConfirmAsync();
        }
        else if (ViewModel.SelectedGroup != null)
        {
            args.Handled = true;
            await DeleteSingleGroupWithConfirmAsync(ViewModel.SelectedGroup);
        }
    }

    private void SelectModeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isSelectionMode = SelectModeToggle.IsChecked == true;
        HomophonesCollectionView.SelectionMode = _isSelectionMode ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single;
        SelectionActionBar.Visibility = _isSelectionMode ? Visibility.Visible : Visibility.Collapsed;
        if (!_isSelectionMode)
        {
            _selectedGroupIds.Clear();
        }
        UpdateSelectionSummary();
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        _selectedGroupIds.Clear();
        foreach (var group in ViewModel.Groups)
        {
            _selectedGroupIds.Add(group.Id);
        }
        HomophonesCollectionView.SelectAll();
        UpdateSelectionSummary();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        _selectedGroupIds.Clear();
        HomophonesCollectionView.ClearSelection();
        UpdateSelectionSummary();
    }

    private void HomophonesCollectionView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isSelectionMode) return;
        foreach (var added in e.AddedItems.OfType<HomophoneGroupDto>())
        {
            _selectedGroupIds.Add(added.Id);
        }
        foreach (var removed in e.RemovedItems.OfType<HomophoneGroupDto>())
        {
            _selectedGroupIds.Remove(removed.Id);
        }
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        int count = _selectedGroupIds.Count;
        SelectedCountText.Text = string.Format(Loc.GetString("Selection_SelectedCount"), count);
        BulkDeleteButton.IsEnabled = count > 0;
    }

    private async void BulkDelete_Click(object sender, RoutedEventArgs e) => await BulkDeleteWithConfirmAsync();

    private async Task BulkDeleteWithConfirmAsync()
    {
        if (_selectedGroupIds.Count == 0) return;
        try
        {
            var ids = _selectedGroupIds.ToList();
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            bool confirmed = await _confirmDialogService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Action_DeleteSelected"),
                string.Format(Loc.GetString("Homophones_BulkDeleteConfirmMessage"), ids.Count),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (!confirmed) return;

            await ViewModel.DeleteGroupsAsync(ids, _viewCts?.Token ?? CancellationToken.None);
            _selectedGroupIds.Clear();
            SelectModeToggle.IsChecked = false;
            _isSelectionMode = false;
            HomophonesCollectionView.SelectionMode = ListViewSelectionMode.Single;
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

    private async Task OpenGroupEditorAsync(HomophoneGroupDto? existing)
    {
        try
        {
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            var dialog = new HomophoneEditorDialog(Loc, existing);
            var result = await DialogHelper.ShowDialogAsync(dialog, xamlRoot);
            if (result != ContentDialogResult.Primary) return;

            if (existing == null && dialog.CreatedGroupResult != null)
            {
                await ViewModel.SaveGroupAsync(dialog.CreatedGroupResult, _viewCts?.Token ?? CancellationToken.None);
                _toastService.ShowSuccess(Loc.GetString("Msg_SavedSuccessfully"));
            }
            else if (existing != null && dialog.UpdatedGroupResult != null)
            {
                await ViewModel.UpdateGroupAsync(dialog.UpdatedGroupResult, _viewCts?.Token ?? CancellationToken.None);
                _toastService.ShowSuccess(Loc.GetString("Msg_SavedSuccessfully"));
            }

            SyncCollectionState();
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async Task DeleteSingleGroupWithConfirmAsync(HomophoneGroupDto group)
    {
        var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
        bool confirmed = await _confirmDialogService.ShowConfirmAsync(
            xamlRoot,
            Loc.GetString("Action_Delete"),
            string.Format(Loc.GetString("Homophones_DeleteConfirmMessage"), group.TermsSummary),
            Loc.GetString("Action_Delete"),
            Loc.GetString("Action_Cancel"),
            isDanger: true);

        if (!confirmed) return;

        await ViewModel.DeleteGroupAsync(group.Id, _viewCts?.Token ?? CancellationToken.None);
        SyncCollectionState();
        _toastService.ShowSuccess(Loc.GetString("Msg_DeletedSuccessfully"));
    }

    private async void SmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var xamlRoot = DialogHelper.ResolveXamlRoot(XamlRoot) ?? XamlRoot;
            var dialog = new SmartImportDialog(fmt => ViewModel.GetSampleTemplate(fmt), isGrammarMode: false, isHomophoneMode: true);
            await DialogHelper.ShowDialogAsync(dialog, xamlRoot);
            if (dialog.WasCommitted)
            {
                await ViewModel.LoadGroupsAsync(_viewCts?.Token ?? CancellationToken.None);
                SyncCollectionState();
                var count = (dialog.CommitResult?.TotalImported ?? 0) + (dialog.CommitResult?.TotalUpdated ?? 0);
                _toastService.ShowSuccess(string.Format(Loc.GetString("SmartImport_Toast_Success"), count));
            }
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }

    private async void ExportJson_Click(object sender, RoutedEventArgs e) => await ExportHomophonesAsync("json", ".json");
    private async void ExportCsv_Click(object sender, RoutedEventArgs e) => await ExportHomophonesAsync("csv", ".csv");
    private async void ExportTxt_Click(object sender, RoutedEventArgs e) => await ExportHomophonesAsync("txt", ".txt");

    private async Task ExportHomophonesAsync(string format, string extension)
    {
        try
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"Lexora_Homophones_{DateTime.Now:yyyyMMdd}"
            };
            picker.FileTypeChoices.Add($"Homophones Export ({extension})", [extension]);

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
                taskProgress?.Report(new BackgroundTaskProgress(Guid.Empty, Loc.GetString("Vocab_Export"), BackgroundTaskState.Running, 30));
                var content = await ViewModel.ExportAsync(format, ct);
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
                await RunExportAsync(null, CancellationToken.None);
                _toastService.ShowSuccess(Loc.GetString("Msg_ExportSuccess"));
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelled
        }
        catch (Exception ex)
        {
            _toastService.ShowError(ex.Message);
        }
    }
}
