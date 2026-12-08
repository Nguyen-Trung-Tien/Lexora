using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Controls.Shared;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Lexora.Presentation.Views.Review;
using Lexora.Presentation.Views.Vocabulary;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Lexora.Presentation.Views.Lexicon;

public sealed partial class DictionarySubView : UserControl
{
    public VocabularyViewModel ViewModel { get; }
    public ILocalizationService Loc { get; }
    private readonly IConfirmDialogService _confirmDialogService;
    private readonly IToastNotificationService _toastService;
    private readonly INavigationService _navigationService;
    private readonly ILearningStorageService? _storageService;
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

        InitializeComponent();

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += SearchDebounceTimer_Tick;

        SizeChanged += (_, e) => UpdateCompactPaneState(e.NewSize.Width);
        Loaded += async (_, _) =>
        {
            PopulateFilterCombos();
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
        Bindings.Update();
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
        if (ViewModel.SelectedWord != null && DetailPane != null)
        {
            Motion.CompositionMotion.AnimatePageEntrance(DetailPane, offsetY: 8f, durationMs: Motion.MotionTokens.FastMs);
        }

        if (ActualWidth > 0 && ActualWidth < 900 && ViewModel.SelectedWord != null)
        {
            _isCompactShowingDetail = true;
            UpdateCompactPaneState(ActualWidth);
        }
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
        if (ViewModel.SelectedWord == null) return;
        args.Handled = true;
        await DeleteWordWithConfirmAsync(ViewModel.SelectedWord);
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
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var dialog = new SmartImportDialog(format => ViewModel.GetSampleTemplate(format)) { XamlRoot = xamlRoot };
            await dialog.ShowAsyncSafe(xamlRoot);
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
        var editItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Edit"), Tag = word, Icon = new FontIcon { Glyph = "\uE70F" } };
        editItem.Click += ContextEdit_Click;
        var ukItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_PlayUkPronunciation"), Tag = word, Icon = new FontIcon { Glyph = "\uE767" } };
        ukItem.Click += ContextPlayUk_Click;
        var usItem = new MenuFlyoutItem { Text = Loc.GetString("Vocab_PlayUsPronunciation"), Tag = word, Icon = new FontIcon { Glyph = "\uE767" } };
        usItem.Click += ContextPlayUs_Click;
        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = word, Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += ContextDelete_Click;

        flyout.Items.Add(editItem);
        flyout.Items.Add(ukItem);
        flyout.Items.Add(usItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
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
