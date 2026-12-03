using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.Vocabulary;

public sealed partial class VocabularyPage : Page, ILocalizableView, IThemeAwareView
{
    public VocabularyViewModel ViewModel { get; }
    public Lexora.Presentation.Services.ILocalizationService Loc { get; }
    private bool _isInitializing = true;
    private readonly IToastNotificationService? _toastService;
    private readonly INavigationService _navigationService;

    public VocabularyPage()
    {
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ViewModel = App.Current.Services.GetRequiredService<VocabularyViewModel>();
        Loc = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.ILocalizationService>();
        _toastService = App.Current.Services.GetService<IToastNotificationService>();
        _navigationService = App.Current.Services.GetRequiredService<INavigationService>();
        _isInitializing = true;

        InitializeComponent();

        PopulateFilterCombos();

        Unloaded += (s, e) =>
        {
            _searchDebounceTimer?.Stop();
            ViewModel.PropertyChanged -= ViewModel_StatusPropertyChanged;
            var sm = App.Current.Services.GetService<IShortcutManager>();
            sm?.UnregisterPageShortcuts(typeof(VocabularyPage));
        };

        _searchDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _searchDebounceTimer.Tick += async (s, e) =>
        {
            try
            {
                _searchDebounceTimer.Stop();
                var currentQuery = SearchBox?.Text ?? string.Empty;
                await UpdateSearchSuggestionsAsync(currentQuery);
                await ViewModel.LoadWordsAsync();
                ViewModel.ApplyUnitFilter();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VocabularyPage] SearchDebounce error: {ex.Message}");
            }
        };

        Loaded += async (s, e) =>
        {
            try
            {
                ViewModel.PropertyChanged -= ViewModel_StatusPropertyChanged;
                ViewModel.PropertyChanged += ViewModel_StatusPropertyChanged;
                RegisterShortcuts();

                if (ViewModel.Words.Count == 0)
                {
                    _isInitializing = true;
                    await ViewModel.InitializeAsync();
                    PopulateTopicFilterCombo();
                }
                UpdateViewModeButtons();
                UpdateResponsiveLayout(ActualWidth);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VocabularyPage] Loaded error: {ex.Message}");
            }
            finally
            {
                _isInitializing = false;
            }
        };

        SizeChanged += (s, e) => UpdateResponsiveLayout(e.NewSize.Width);

        ActualThemeChanged += (s, e) => OnThemeChanged();
    }

    private void ViewModel_StatusPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ViewModel.StatusMessage)) return;

        DispatcherQueue?.TryEnqueue(() =>
        {
            if (StatusInfoBar == null) return;
            var msg = ViewModel.StatusMessage;
            StatusInfoBar.IsOpen = !string.IsNullOrWhiteSpace(msg);
            StatusInfoBar.Severity = (!string.IsNullOrWhiteSpace(msg) &&
                (msg.Contains("error", StringComparison.OrdinalIgnoreCase)
                 || msg.Contains("lỗi", StringComparison.OrdinalIgnoreCase)
                 || msg.Contains("fail", StringComparison.OrdinalIgnoreCase)))
                ? InfoBarSeverity.Error
                : InfoBarSeverity.Informational;
        });
    }

    private void StatusInfoBar_Closed(InfoBar sender, InfoBarClosedEventArgs args)
    {
        ViewModel.StatusMessage = string.Empty;
    }

    private void UpdateResponsiveLayout(double width)
    {
        if (TopCommandBarGrid == null || WordMasterDetailGrid == null || ViewModeContainer == null || SearchBox == null || ActionControlsScrollViewer == null) return;

        if (width < 960)
        {
            if (TopCommandBarGrid.RowDefinitions.Count == 0)
            {
                TopCommandBarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                TopCommandBarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                TopCommandBarGrid.RowSpacing = 8;
            }

            Grid.SetRow(ViewModeContainer, 0);
            Grid.SetColumn(ViewModeContainer, 0);
            Grid.SetRow(SearchBox, 0);
            Grid.SetColumn(SearchBox, 1);
            Grid.SetColumnSpan(SearchBox, 1);

            Grid.SetRow(ActionControlsScrollViewer, 1);
            Grid.SetColumn(ActionControlsScrollViewer, 0);
            Grid.SetColumnSpan(ActionControlsScrollViewer, 3);

            if (WordMasterDetailGrid.ColumnDefinitions.Count >= 2)
            {
                WordMasterDetailGrid.ColumnDefinitions[0].Width = new GridLength(285, GridUnitType.Pixel);
            }
        }
        else
        {
            if (TopCommandBarGrid.RowDefinitions.Count > 0)
            {
                TopCommandBarGrid.RowDefinitions.Clear();
                TopCommandBarGrid.RowSpacing = 0;
            }

            Grid.SetRow(ViewModeContainer, 0);
            Grid.SetColumn(ViewModeContainer, 0);
            Grid.SetRow(SearchBox, 0);
            Grid.SetColumn(SearchBox, 1);
            Grid.SetColumnSpan(SearchBox, 1);

            Grid.SetRow(ActionControlsScrollViewer, 0);
            Grid.SetColumn(ActionControlsScrollViewer, 2);
            Grid.SetColumnSpan(ActionControlsScrollViewer, 1);

            if (WordMasterDetailGrid.ColumnDefinitions.Count >= 2)
            {
                WordMasterDetailGrid.ColumnDefinitions[0].Width = new GridLength(340, GridUnitType.Pixel);
            }
        }
    }

    public void OnLanguageChanged()
    {
        void UpdateUI()
        {
            var wasInit = _isInitializing;
            _isInitializing = true;
            PopulateFilterCombos();
            PopulateTopicFilterCombo();
            _isInitializing = wasInit;
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateUI);
        }
    }

    public void OnThemeChanged()
    {
        void UpdateThemeUI()
        {
            UpdateViewModeButtons();
            Bindings.Update();
        }

        if (DispatcherQueue.HasThreadAccess)
        {
            UpdateThemeUI();
        }
        else
        {
            DispatcherQueue.TryEnqueue(UpdateThemeUI);
        }
    }

    private void PopulateFilterCombos()
    {
        var prevLevelIdx = LevelFilterCombo.SelectedIndex >= 0 ? LevelFilterCombo.SelectedIndex : 0;
        var prevPosIdx = PosFilterCombo.SelectedIndex >= 0 ? PosFilterCombo.SelectedIndex : 0;
        var prevStatusIdx = StatusFilterCombo.SelectedIndex >= 0 ? StatusFilterCombo.SelectedIndex : 0;
        var prevExamIdx = ExamFilterCombo.SelectedIndex >= 0 ? ExamFilterCombo.SelectedIndex : 0;
        var prevSortIdx = SortCombo.SelectedIndex >= 0 ? SortCombo.SelectedIndex : 0;

        // Populate Level combo
        var levels = new List<object> { Loc.GetString("Vocab_AllLevels") };
        levels.AddRange(Enum.GetValues<CefrLevel>().Cast<object>());
        LevelFilterCombo.ItemsSource = levels;
        LevelFilterCombo.SelectedIndex = prevLevelIdx < levels.Count ? prevLevelIdx : 0;

        // Populate POS combo
        var posList = new List<object> { Loc.GetString("Vocab_AllPos") };
        posList.AddRange(Enum.GetValues<PartOfSpeech>().Cast<object>());
        PosFilterCombo.ItemsSource = posList;
        PosFilterCombo.SelectedIndex = prevPosIdx < posList.Count ? prevPosIdx : 0;

        // Populate Status combo
        var statuses = new List<object> { Loc.GetString("Vocab_AllStatus") };
        statuses.AddRange(Enum.GetValues<LearningStatus>().Cast<object>());
        StatusFilterCombo.ItemsSource = statuses;
        StatusFilterCombo.SelectedIndex = prevStatusIdx < statuses.Count ? prevStatusIdx : 0;

        // Populate Exam combo
        var exams = new List<object> { Loc.GetString("Vocab_AllExams") };
        exams.AddRange(Enum.GetValues<ExamType>().Cast<object>());
        ExamFilterCombo.ItemsSource = exams;
        ExamFilterCombo.SelectedIndex = prevExamIdx < exams.Count ? prevExamIdx : 0;

        // Populate Sort combo
        SortCombo.ItemsSource = new List<string>
        {
            Loc.GetString("Vocab_SortRelevance"),
            Loc.GetString("Vocab_SortTermAsc"),
            Loc.GetString("Vocab_SortTermDesc"),
            Loc.GetString("Vocab_SortLevelAsc"),
            Loc.GetString("Vocab_SortLevelDesc"),
            Loc.GetString("Vocab_SortDateNewest"),
            Loc.GetString("Vocab_SortDateOldest"),
            Loc.GetString("Vocab_SortPosAsc"),
            Loc.GetString("Vocab_SortMultiPos")
        };
        SortCombo.SelectedIndex = prevSortIdx < 9 ? prevSortIdx : 0;
    }

    private void PopulateTopicFilterCombo()
    {
        var currentSelectedId = ViewModel.SelectedTopicId;
        TopicFilterCombo.SelectionChanged -= TopicFilterCombo_SelectionChanged;
        TopicFilterCombo.Items.Clear();

        var allItem = new ComboBoxItem
        {
            Content = Loc.GetString("Vocab_AllTopics"),
            Tag = null
        };
        ToolTipService.SetToolTip(allItem, Loc.GetString("Vocab_AllTopics"));
        TopicFilterCombo.Items.Add(allItem);

        int selectedIndex = 0;
        int idx = 1;
        foreach (var topic in ViewModel.AvailableTopics)
        {
            var item = new ComboBoxItem
            {
                Content = topic.Name,
                Tag = topic.Id
            };
            ToolTipService.SetToolTip(item, topic.Name);
            TopicFilterCombo.Items.Add(item);

            if (currentSelectedId.HasValue && topic.Id == currentSelectedId.Value)
            {
                selectedIndex = idx;
            }
            idx++;
        }

        TopicFilterCombo.SelectedIndex = selectedIndex;
        if (TopicFilterCombo.SelectedItem is ComboBoxItem initialCbi && initialCbi.Content != null)
        {
            ToolTipService.SetToolTip(TopicFilterCombo, initialCbi.Content.ToString());
        }
        TopicFilterCombo.SelectionChanged += TopicFilterCombo_SelectionChanged;
    }

    private readonly DispatcherTimer _searchDebounceTimer;

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        OnLanguageChanged();
        OnThemeChanged();
        try
        {
            RegisterShortcuts();
            if (e.Parameter is Guid wordId && wordId != Guid.Empty)
            {
                await ViewModel.SelectWordByIdAsync(wordId);
                if (ViewModel.SelectedWord != null)
                {
                    WordsListView.ScrollIntoView(ViewModel.SelectedWord);
                }
            }
            else if (e.Parameter is string query && !string.IsNullOrWhiteSpace(query))
            {
                SearchBox.Text = query;
                ViewModel.SearchTerm = query;
                await ViewModel.LoadWordsAsync();
                ViewModel.ApplyUnitFilter();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] OnNavigatedTo error: {ex.Message}");
        }
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs e)
    {
        if (e.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
        {
            ViewModel.SearchTerm = sender.Text;
            if (string.IsNullOrWhiteSpace(sender.Text) || sender.Text.Length < 2)
            {
                sender.ItemsSource = null;
            }
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Start();
        }
        else if (e.Reason == AutoSuggestionBoxTextChangeReason.ProgrammaticChange)
        {
            ViewModel.SearchTerm = sender.Text;
        }
    }

    private async Task UpdateSearchSuggestionsAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
        {
            SearchBox.ItemsSource = null;
            return;
        }

        try
        {
            var suggestions = new List<SmartSearchSuggestion>();

            // 1. Direct word matches
            var matchedWords = await ViewModel.SearchWordSuggestionsAsync(query);

            foreach (var w in matchedWords.Take(6))
            {
                var posLabel = !string.IsNullOrWhiteSpace(w.PartsOfSpeechDisplay)
                    ? w.PartsOfSpeechDisplay
                    : LocalizationHelper.FormatPartOfSpeech(w.PrimaryPartOfSpeech);

                suggestions.Add(new SmartSearchSuggestion
                {
                    Title = w.Term,
                    Subtitle = string.IsNullOrWhiteSpace(w.PrimaryDefinition)
                        ? posLabel
                        : $"{posLabel} • {w.PrimaryDefinition}",
                    Glyph = "\uE8BD",
                    SearchTerm = w.Term,
                    TargetType = "Word"
                });
            }

            // 2. Typo suggestions if few or no direct matches
            if (suggestions.Count < 3)
            {
                var typoCandidates = await ViewModel.GetClosestSuggestionsAsync(query, 4);
                var didYouMean = Loc.GetString("Vocab_DidYouMean");
                foreach (var s in typoCandidates.Take(3))
                {
                    if (!suggestions.Any(x => x.Title.Equals(s, StringComparison.OrdinalIgnoreCase)))
                    {
                        suggestions.Add(new SmartSearchSuggestion
                        {
                            Title = s,
                            Subtitle = $"{didYouMean} {s}?",
                            Glyph = "\uE946",
                            SearchTerm = s,
                            TargetType = "Typo"
                        });
                    }
                }
            }

            SearchBox.ItemsSource = suggestions.Count > 0 ? suggestions : null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] UpdateSearchSuggestionsAsync error: {ex.Message}");
            SearchBox.ItemsSource = null;
        }
    }

    private async void SearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is SmartSearchSuggestion suggestion)
        {
            var target = suggestion.SearchTerm ?? suggestion.Title;
            sender.Text = target;
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.ApplySearchTermAsync(target), nameof(SearchBox_SuggestionChosen));
        }
    }

    private async void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var target = (args.ChosenSuggestion as SmartSearchSuggestion)?.SearchTerm
            ?? (args.ChosenSuggestion as SmartSearchSuggestion)?.Title
            ?? args.QueryText?.Trim();

        if (!string.IsNullOrWhiteSpace(target))
        {
            sender.Text = target;
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.ApplySearchTermAsync(target), nameof(SearchBox_QuerySubmitted));
        }
    }

    private async void TopicFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            if (TopicFilterCombo.SelectedItem is ComboBoxItem cbi)
            {
                ToolTipService.SetToolTip(TopicFilterCombo, cbi.Content?.ToString());
                ViewModel.SelectedTopicId = cbi.Tag as Guid?;
            }
            else
            {
                ViewModel.SelectedTopicId = null;
                ToolTipService.SetToolTip(TopicFilterCombo, null);
            }
            await ViewModel.LoadWordsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] TopicFilterCombo_SelectionChanged error: {ex.Message}");
        }
    }


    private async void LevelFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            if (LevelFilterCombo.SelectedItem is CefrLevel level)
            {
                ViewModel.SelectedLevel = level;
            }
            else
            {
                ViewModel.SelectedLevel = null;
            }
            await ViewModel.LoadWordsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] LevelFilterCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private async void PosFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            if (PosFilterCombo.SelectedItem is PartOfSpeech pos)
            {
                ViewModel.SelectedPartOfSpeech = pos;
            }
            else
            {
                ViewModel.SelectedPartOfSpeech = null;
            }
            await ViewModel.LoadWordsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] PosFilterCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private async void StatusFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            if (StatusFilterCombo.SelectedItem is LearningStatus status)
            {
                ViewModel.SelectedStatus = status;
            }
            else
            {
                ViewModel.SelectedStatus = null;
            }
            await ViewModel.LoadWordsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] StatusFilterCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private async void ExamFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            if (ExamFilterCombo.SelectedItem is ExamType exam)
            {
                ViewModel.SelectedExamType = exam;
            }
            else
            {
                ViewModel.SelectedExamType = null;
            }
            await ViewModel.LoadWordsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] ExamFilterCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private async void SortCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            switch (SortCombo.SelectedIndex)
            {
                case 0: // Relevance
                    ViewModel.SortBy = "relevance";
                    ViewModel.IsAscending = false;
                    break;
                case 1: // Term A-Z
                    ViewModel.SortBy = "term";
                    ViewModel.IsAscending = true;
                    break;
                case 2: // Term Z-A
                    ViewModel.SortBy = "term";
                    ViewModel.IsAscending = false;
                    break;
                case 3: // Level low-high
                    ViewModel.SortBy = "level";
                    ViewModel.IsAscending = true;
                    break;
                case 4: // Level high-low
                    ViewModel.SortBy = "level";
                    ViewModel.IsAscending = false;
                    break;
                case 5: // Date newest
                    ViewModel.SortBy = "createdat";
                    ViewModel.IsAscending = false;
                    break;
                case 6: // Date oldest
                    ViewModel.SortBy = "createdat";
                    ViewModel.IsAscending = true;
                    break;
                case 7: // Part of speech
                    ViewModel.SortBy = "pos";
                    ViewModel.IsAscending = true;
                    break;
                case 8: // Multi-POS first
                    ViewModel.SortBy = "multipos";
                    ViewModel.IsAscending = false;
                    break;
            }
            await ViewModel.LoadWordsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] SortCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private async void PageSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (_isInitializing) return;
            if (PageSizeCombo.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Content?.ToString(), out int size))
            {
                await ViewModel.ChangePageSizeAsync(size);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] PageSizeCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private void UnitPageSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (UnitPageSizeCombo.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Content?.ToString(), out int size))
        {
            ViewModel.ChangeUnitPageSize(size);
        }
    }

    private void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = string.Empty;
        TopicFilterCombo.SelectedIndex = 0;
        LevelFilterCombo.SelectedIndex = 0;
        PosFilterCombo.SelectedIndex = 0;
        StatusFilterCombo.SelectedIndex = 0;
        ExamFilterCombo.SelectedIndex = 0;
        SortCombo.SelectedIndex = 0;
        UpdateQuickFilterStyles("All");
        _ = ViewModel.SelectQuickFilterAsync("All");
    }

    private void BtnSelectMode_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ToggleSelectionMode();
        UpdateSelectionModeUI();
    }

    private void UpdateSelectionModeUI()
    {
        if (ViewModel.IsSelectionMode)
        {
            var preservedWord = ViewModel.SelectedWord;
            if (!ViewModel.IsUnitViewMode)
            {
                WordsListView.SelectionMode = ListViewSelectionMode.Multiple;
                if (preservedWord != null)
                {
                    ViewModel.SelectedWord = preservedWord;
                }
                UpdateDeleteSelectedButtonText();
            }
            else
            {
                UpdateAllUnitCheckBoxes();
            }
            TextSelectMode.Text = Loc.GetString("Action_CancelSelection");
            IconSelectMode.Glyph = "\uE711";
        }
        else
        {
            var preservedWord = ViewModel.SelectedWord;
            try
            {
                WordsListView.SelectedItems.Clear();
                WordsListView.SelectionMode = ListViewSelectionMode.Single;
                if (preservedWord != null)
                {
                    ViewModel.SelectedWord = preservedWord;
                    WordsListView.SelectedItem = preservedWord;
                }
                else if (ViewModel.Words.Count > 0)
                {
                    ViewModel.SelectedWord = ViewModel.Words[0];
                    WordsListView.SelectedItem = ViewModel.Words[0];
                }
            }
            catch { }
            TextSelectMode.Text = Loc.GetString("Action_SelectMultiple");
            IconSelectMode.Glyph = "\uE762";
            ViewModel.SelectedWordIds.Clear();
            ViewModel.SelectedContextUnitIds.Clear();
            UpdateDeleteSelectedButtonText();
            UpdateAllUnitCheckBoxes();
        }
    }

    private readonly HashSet<CheckBox> _unitCheckBoxes = new();

    private void UnitSelectionCheckBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox cb)
        {
            _unitCheckBoxes.Add(cb);
            UpdateSingleUnitCheckBox(cb);
        }
    }

    private void UnitSelectionCheckBox_Unloaded(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox cb)
        {
            _unitCheckBoxes.Remove(cb);
        }
    }

    private void UnitSelectionCheckBox_Click(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox cb && cb.Tag is ContextUnitDto unit)
        {
            if (unit.Id != Guid.Empty)
            {
                ViewModel.ToggleContextUnitSelection(unit.Id);
                cb.IsChecked = ViewModel.SelectedContextUnitIds.Contains(unit.Id);
                UpdateDeleteSelectedUnitsButtonText();
            }
        }
    }

    private void UpdateAllUnitCheckBoxes()
    {
        foreach (var cb in _unitCheckBoxes)
        {
            UpdateSingleUnitCheckBox(cb);
        }
        UpdateDeleteSelectedUnitsButtonText();
    }

    private void UpdateSingleUnitCheckBox(CheckBox cb)
    {
        if (cb.Tag is ContextUnitDto unit)
        {
            if (unit.Id == Guid.Empty)
            {
                cb.Visibility = Visibility.Collapsed;
                cb.IsChecked = false;
                cb.IsEnabled = false;
            }
            else
            {
                cb.Visibility = (ViewModel.IsSelectionMode && ViewModel.IsUnitViewMode)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                cb.IsChecked = ViewModel.SelectedContextUnitIds.Contains(unit.Id);
                cb.IsEnabled = true;
            }
        }
    }

    private void UpdateDeleteSelectedUnitsButtonText()
    {
        var count = ViewModel.SelectedContextUnitIds.Count;
        TextDeleteSelectedUnits.Text = string.Format(Loc.GetString("Vocab_DeleteSelectedTopics"), count);
        TextSelectedUnitsCount.Text = string.Format(Loc.GetString("Vocab_SelectedUnitsCount"), count);
        BtnDeleteSelectedUnits.IsEnabled = count > 0;
    }

    private void SelectAllUnits_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SelectAllContextUnits();
        UpdateAllUnitCheckBoxes();
    }

    private void DeselectAllUnits_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.DeselectAllContextUnits();
        UpdateAllUnitCheckBoxes();
    }

    private async void DeleteSelectedUnits_Click(object sender, RoutedEventArgs e)
    {
        var count = ViewModel.SelectedContextUnitIds.Count;
        if (count == 0)
        {
            ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Common_Warning"), Loc.GetString("Vocab_NoTopicsSelected"));
            return;
        }

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var theme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_ConfirmBulkDeleteTopicsTitle"),
                Content = string.Format(Loc.GetString("Vocab_ConfirmBulkDeleteTopicsMsg"), count),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot,
                RequestedTheme = theme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result != ContentDialogResult.Primary) return;

            await DispatcherQueue.EnsureOnUIThreadAsync();

            var idsToDelete = ViewModel.SelectedContextUnitIds.ToList();
            if (idsToDelete.Count == 0) return;

            BtnDeleteSelectedUnits.IsEnabled = false;
            BtnSelectMode.IsEnabled = false;

            int deletedCount = 0;
            Exception? deleteError = null;

            try
            {
                deletedCount = await ViewModel.DeleteSelectedContextUnitsAsync(idsToDelete);
            }
            catch (Exception ex)
            {
                deleteError = ex;
            }
            finally
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                BtnSelectMode.IsEnabled = true;
                PopulateTopicFilterCombo();
                UpdateAllUnitCheckBoxes();
                UpdateSelectionModeUI();

                if (deleteError != null)
                {
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), deleteError.Message);
                }
                else
                {
                    var successMsg = string.Format(Loc.GetString("Vocab_BulkDeleteTopicsSuccess"), deletedCount);
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), successMsg);
                }
            }
        }, nameof(DeleteSelectedUnits_Click));
    }

    private void ShowNotification(InfoBarSeverity severity, string title, string message, int autoCloseMs = 4500)
    {
        var toastService = _toastService ?? App.Current?.Services?.GetService<IToastNotificationService>();
        if (toastService != null)
        {
            var type = severity switch
            {
                InfoBarSeverity.Success => ToastType.Success,
                InfoBarSeverity.Error => ToastType.Error,
                InfoBarSeverity.Warning => ToastType.Warning,
                _ => ToastType.Information
            };
            toastService.Show(type, message, title, autoCloseMs);
        }
    }

    private void WordsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ViewModel.IsSelectionMode &&
            e.AddedItems.Count > 0 &&
            SelectedWordHeaderText is { IsLoaded: true } &&
            WordsListView.ContainerFromItem(e.AddedItems[0]) is UIElement sourceContainer)
        {
            try
            {
                var anim = ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("vocabSelectionTransition", sourceContainer);
                if (!anim.TryStart(SelectedWordHeaderText))
                {
                    anim.Cancel();
                }
            }
            catch
            {
                // Ignore transient animation errors when detail header is not yet measured
            }
        }

        if (!ViewModel.IsSelectionMode)
        {
            return;
        }

        ViewModel.SelectedWordIds.Clear();
        foreach (var item in WordsListView.SelectedItems)
        {
            if (item is WordDto word)
            {
                ViewModel.SelectedWordIds.Add(word.Id);
            }
        }

        // Preserve and update detail pane: display newly clicked/selected word
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is WordDto newlySelectedWord)
        {
            ViewModel.SelectedWord = newlySelectedWord;
        }
        else if (WordsListView.SelectedItems.Count > 0 && WordsListView.SelectedItems[^1] is WordDto lastWord)
        {
            ViewModel.SelectedWord = lastWord;
        }

        UpdateDeleteSelectedButtonText();
    }

    private void SelectAllWords_Click(object sender, RoutedEventArgs e)
    {
        WordsListView.SelectAll();
    }

    private void DeselectAllWords_Click(object sender, RoutedEventArgs e)
    {
        WordsListView.SelectedItems.Clear();
    }

    private void UpdateDeleteSelectedButtonText()
    {
        TextDeleteSelected.Text = string.Format(Loc.GetString("Action_DeleteSelected"), ViewModel.SelectedWordIds.Count);
        BtnDeleteSelectedWords.IsEnabled = ViewModel.SelectedWordIds.Count > 0;
    }

    private async void DeleteSelectedWords_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWordIds.Count == 0) return;

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var count = ViewModel.SelectedWordIds.Count;
            var theme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_ConfirmBulkDeleteTitle"),
                Content = string.Format(Loc.GetString("Vocab_ConfirmBulkDeleteMsg"), count),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot,
                RequestedTheme = theme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result != ContentDialogResult.Primary) return;

            await DispatcherQueue.EnsureOnUIThreadAsync();

            var idsToDelete = ViewModel.SelectedWordIds.ToList();
            if (idsToDelete.Count == 0) return;

            BtnDeleteSelectedWords.IsEnabled = false;
            BtnSelectMode.IsEnabled = false;

            int deletedCount = 0;
            Exception? deleteError = null;

            try
            {
                deletedCount = await ViewModel.DeleteSelectedWordsAsync(idsToDelete);
            }
            catch (Exception ex)
            {
                deleteError = ex;
            }
            finally
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                BtnSelectMode.IsEnabled = true;
                UpdateSelectionModeUI();

                if (deleteError != null)
                {
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), deleteError.Message);
                }
                else
                {
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Vocab_BulkDeleteSuccessMsg"), deletedCount));
                }
            }
        }, nameof(DeleteSelectedWords_Click));
    }

    private async void AssignSelectedToTopic_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWordIds.Count == 0) return;

        if (ViewModel.AvailableTopics.Count == 0)
        {
            ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Common_Warning"), Loc.GetString("Vocab_NoTopicsAvailable"));
            return;
        }

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var selectedIds = ViewModel.SelectedWordIds.ToList();
            var count = selectedIds.Count;

            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var dialog = new AssignTopicDialog(ViewModel.AvailableTopics, count)
            {
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary && dialog.SelectedTopicId.HasValue)
            {
                var targetTopicId = dialog.SelectedTopicId.Value;
                var topic = ViewModel.AvailableTopics.FirstOrDefault(t => t.Id == targetTopicId);
                var topicName = topic?.Name ?? string.Empty;

                try
                {
                    await ViewModel.AssignWordsToTopicAsync(targetTopicId, selectedIds);
                    ViewModel.SelectedWordIds.Clear();
                    ViewModel.IsSelectionMode = false;
                    UpdateSelectionModeUI();

                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Common_Success"), string.Format(Loc.GetString("Vocab_AssignSuccess"), count, topicName));
                }
                catch (Exception ex)
                {
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Common_Error"), ex.Message);
                }
            }
        }, nameof(AssignSelectedToTopic_Click));
    }

    private async void QuickFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string filter)
        {
            try
            {
                await ViewModel.SelectQuickFilterAsync(filter);
                UpdateQuickFilterStyles(filter);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VocabularyPage] QuickFilter error: {ex.Message}");
            }
        }
    }

    private void UpdateQuickFilterStyles(string activeFilter)
    {
        SetChipStyle(ChipFilterAll, activeFilter == "All");
        SetChipStyle(ChipFilterDueToday, activeFilter == "DueToday");
        SetChipStyle(ChipFilterWeak, activeFilter == "Weak");
        SetChipStyle(ChipFilterLeech, activeFilter == "Leech");
        SetChipStyle(ChipFilterLearning, activeFilter == "Learning");
        SetChipStyle(ChipFilterMastered, activeFilter == "Mastered");
        SetChipStyle(ChipFilterNew, activeFilter == "New");
    }

    private void SetChipStyle(Button? btn, bool isActive)
    {
        if (btn == null) return;
        if (isActive)
        {
            btn.Style = (Style)App.Current.Resources["AccentButtonStyle"];
        }
        else
        {
            btn.Style = (Style)App.Current.Resources["DefaultButtonStyle"];
        }
    }

    private async void AddWordButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var soundFeedback = App.Current.Services.GetService<Lexora.Presentation.Services.ISoundFeedbackService>();
            soundFeedback?.PlaySoftTapSound();

            var xamlRoot = (sender as FrameworkElement)?.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new WordEditorDialog(null, ViewModel.AvailableTopics, ViewModel.AvailableExamTags)
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if ((result == ContentDialogResult.Primary || dialog.ResultDto != null) && dialog.ResultDto != null)
            {
                await ViewModel.SaveWordAsync(dialog.ResultDto);
                PopulateTopicFilterCombo();
                Bindings.Update();

                CardSaveSuccessStoryboard.Begin();
                soundFeedback?.PlayCardFlipSound();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), string.Format(Loc.GetString("Vocab_Status_WordAdded"), dialog.ResultDto.Term));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] AddWord error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_AddWord"), ex.Message);
        }
    }

    private async void CopyWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;

        try
        {
            var textToCopy = ViewModel.SelectedWord.Term;
            if (!string.IsNullOrWhiteSpace(ViewModel.SelectedWord.PrimaryDefinition))
            {
                textToCopy += $" - {ViewModel.SelectedWord.PrimaryDefinition}";
            }

            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(textToCopy);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);

            // Visual feedback: checkmark + "Đã sao chép!"
            IconCopyWord.Glyph = "\uE73E";
            if (App.Current.Resources.TryGetValue("SystemFillColorSuccessBrush", out var successBrush) && successBrush is Microsoft.UI.Xaml.Media.Brush bSuccess)
            {
                IconCopyWord.Foreground = bSuccess;
                TextCopyWord.Foreground = bSuccess;
            }
            TextCopyWord.Text = Loc.GetString("Action_Copied");

            await Task.Delay(1800);

            IconCopyWord.Glyph = "\uE8C8";
            IconCopyWord.ClearValue(FontIcon.ForegroundProperty);
            TextCopyWord.Text = Loc.GetString("Action_Copy");
            TextCopyWord.ClearValue(TextBlock.ForegroundProperty);
        }
        catch
        {
            // Clipboard fallback
        }
    }

    private async void EditWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;

        try
        {
            // Smooth connected pre-launch card spring
            CardMorphStoryboard.Begin();
            var soundFeedback = App.Current.Services.GetService<Lexora.Presentation.Services.ISoundFeedbackService>();
            soundFeedback?.PlaySoftTapSound();

            var xamlRoot = (sender as FrameworkElement)?.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new WordEditorDialog(ViewModel.SelectedWord, ViewModel.AvailableTopics, ViewModel.AvailableExamTags)
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if ((result == ContentDialogResult.Primary || dialog.ResultDto != null) && dialog.ResultDto != null)
            {
                await ViewModel.SaveWordAsync(dialog.ResultDto);
                PopulateTopicFilterCombo();
                Bindings.Update();

                // Smooth return bounce + pleasant completion feedback
                CardSaveSuccessStoryboard.Begin();
                soundFeedback?.PlayCardFlipSound();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Edit"), string.Format(Loc.GetString("Vocab_Status_WordUpdated"), dialog.ResultDto.Term));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] EditWord error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Edit"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_EditWord"), ex.Message);
        }
    }

    private async void DeleteWordButton_Click(object sender, RoutedEventArgs e)
    {
        var wordToDelete = ViewModel.SelectedWord;
        if (wordToDelete == null) return;
        var wordId = wordToDelete.Id;
        var wordTerm = wordToDelete.Term;

        try
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_DeleteTitle"),
                Content = string.Format(Loc.GetString("Vocab_DeleteConfirm"), wordTerm),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary)
            {
                try
                {
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    await ViewModel.DeleteWordAsync(wordId);
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Vocab_Status_WordDeleted"), wordTerm));
                }
                catch (Exception ex)
                {
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] DeleteWord error: {ex.Message}");
        }
    }

    private async void PlayUkAudio_Click(object sender, RoutedEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (BtnPlayUk != null) BtnPlayUk.IsEnabled = false;
            if (IconPlayUk != null) IconPlayUk.Glyph = "\uE995";
        });
        try
        {
            await ViewModel.PlayPronunciationAsync("uk");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] PlayUkAudio error: {ex.Message}");
        }
        finally
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (IconPlayUk != null) IconPlayUk.Glyph = "\uE768";
                if (BtnPlayUk != null) BtnPlayUk.IsEnabled = true;
            });
        }
    }

    private async void PlayUsAudio_Click(object sender, RoutedEventArgs e)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (BtnPlayUs != null) BtnPlayUs.IsEnabled = false;
            if (IconPlayUs != null) IconPlayUs.Glyph = "\uE995";
        });
        try
        {
            await ViewModel.PlayPronunciationAsync("us");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] PlayUsAudio error: {ex.Message}");
        }
        finally
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (IconPlayUs != null) IconPlayUs.Glyph = "\uE768";
                if (BtnPlayUs != null) BtnPlayUs.IsEnabled = true;
            });
        }
    }

    private void OpenKnowledgeGraph_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            if (SelectedWordHeaderText is { IsLoaded: true })
            {
                ConnectedAnimationService.GetForCurrentView().PrepareToAnimate("vocabToGraphTransition", SelectedWordHeaderText);
            }
            _navigationService.Navigate(typeof(KnowledgeGraphPage), ViewModel.SelectedWord.Id);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async void OpenKnowledgeGraphPopup_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            var graphService = App.GetScopeProviderFor(ViewModel).GetRequiredService<Lexora.Application.Interfaces.IVocabularyKnowledgeGraphService>();
            var audioService = App.Current.Services.GetService<IAudioPlayerService>();
            var dialog = new KnowledgeGraphDialog(ViewModel.SelectedWord.Id, graphService, Loc, audioService)
            {
                XamlRoot = this.XamlRoot
            };
            await dialog.ShowAsyncSafe(this.XamlRoot);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private void ViewRelatedHomophones_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.RelatedHomophoneGroup == null) return;
        try
        {
            _navigationService.Navigate(typeof(HomophonesPage), ViewModel.RelatedHomophoneGroup.Title);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async void OpenListeningLab_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var labService = App.GetScopeProviderFor(ViewModel).GetRequiredService<Lexora.Application.Interfaces.IPronunciationListeningLabService>();
            var audioService = App.Current.Services.GetService<IAudioPlayerService>();
            var dialog = new ListeningLabDialog(labService, Loc, audioService)
            {
                XamlRoot = xamlRoot
            };
            await dialog.ShowAsyncSafe(xamlRoot);
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
        }
    }

    private async void QuickListenButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is Button btn && btn.DataContext is WordDto w)
            {
                var audioService = App.Current.Services.GetRequiredService<IAudioPlayerService>();
                var prefsService = App.Current.Services.GetRequiredService<IUserPreferencesService>();
                var accent = prefsService.GetPreferences().PreferredAccent ?? "uk";
                await audioService.PlayPronunciationAsync(w.Term, accent);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] QuickListen error: {ex.Message}");
        }
    }

    private async void RememberedButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            if (sender is Button btn) btn.IsEnabled = false;
            await ViewModel.MarkWordStatusAsync(remembered: true);
            _toastService?.ShowSuccess(Loc.GetString("Vocab_MarkRemembered"));
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Vocab_ErrorMarkStatus"));
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ErrorMarkStatus"), ex.Message);
        }
        finally
        {
            if (sender is Button btn2) btn2.IsEnabled = true;
        }
    }

    private async void NotRememberedButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;
        try
        {
            if (sender is Button btn) btn.IsEnabled = false;
            await ViewModel.MarkWordStatusAsync(remembered: false);
            _toastService?.ShowInfo(Loc.GetString("Vocab_MarkNotRemembered"));
        }
        catch (Exception ex)
        {
            _toastService?.ShowError(ex.Message, Loc.GetString("Vocab_ErrorMarkStatus"));
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ErrorMarkStatus"), ex.Message);
        }
        finally
        {
            if (sender is Button btn2) btn2.IsEnabled = true;
        }
    }

    private async void ExportJson_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("json", "JSON Vocabulary File", ".json", (p) => ViewModel.ExportToJsonAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("csv", "CSV Vocabulary File", ".csv", (p) => ViewModel.ExportToCsvAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportTxt_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("txt", "TXT Vocabulary File", ".txt", (p) => ViewModel.ExportToTxtAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportAnkiTsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("tsv", "Anki Flashcard Deck (.tsv)", ".tsv", (p) => ViewModel.ExportToAnkiTsvAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportVocabOnlyJson_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("json", "JSON Vocabulary Only File", ".json", (p) => ViewModel.ExportVocabularyOnlyJsonAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportVocabOnlyCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("csv", "CSV Vocabulary Only File", ".csv", (p) => ViewModel.ExportVocabularyOnlyCsvAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportVocabOnlyTxt_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("txt", "TXT Vocabulary Only File", ".txt", (p) => ViewModel.ExportVocabularyOnlyTxtAsync(progress: p));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async Task PerformExportAsync(string format, string fileTypeDesc, string extension, Func<IProgress<ProgressReport>, Task<string>> exportFunc)
    {
        var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
        var progressDialog = new OperationProgressDialog
        {
            Title = Loc.GetString("Progress_ExportingTitle"),
            XamlRoot = this.XamlRoot,
            RequestedTheme = activeTheme
        };
        progressDialog.SetIndeterminate(Loc.GetString("Progress_PreparingExport"), Loc.GetString("Progress_PleaseWait"));
        _ = progressDialog.ShowAsyncSafe();

        try
        {
            var progress = new Progress<ProgressReport>(report =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    progressDialog.SetDeterminate(report.Percent, report.Message, report.StepDetail);
                });
            });

            var content = await exportFunc(progress);
            progressDialog.HideSafe();
            await Task.Yield();

            var defaultName = $"lexora_export_{DateTime.Now:yyyyMMdd_HHmmss}";
            await ExportFileAsync(content, defaultName, extension, fileTypeDesc);
        }
        catch (Exception ex)
        {
            progressDialog.HideSafe();
            await Task.Yield();
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Vocab_ExportFailedTitle"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async Task ExportFileAsync(string content, string defaultName, string extension, string fileTypeDescription)
    {
        string? savedPath = null;
        try
        {
            var savePicker = new FileSavePicker();
            savePicker.SuggestedStartLocation = PickerLocationId.Desktop;
            savePicker.FileTypeChoices.Add(fileTypeDescription, new List<string> { extension });
            savePicker.SuggestedFileName = defaultName;

            var mainWindow = App.Current.MainWindow;
            if (mainWindow != null)
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(mainWindow);
                WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hwnd);
            }

            var file = await savePicker.PickSaveFileAsync();
            await DispatcherQueue.EnsureOnUIThreadAsync();
            if (file != null)
            {
                await Windows.Storage.FileIO.WriteTextAsync(file, content);
                savedPath = file.Path;
            }
            else
            {
                // User cancelled
                return;
            }
        }
        catch
        {
            // Fallback: save to Desktop if picker initialization fails
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            savedPath = Path.Combine(desktop, $"{defaultName}{extension}");
            await File.WriteAllTextAsync(savedPath, content);
        }

        if (!string.IsNullOrEmpty(savedPath))
        {
            ShowNotification(InfoBarSeverity.Success, Loc.GetString("Vocab_ExportCompleteTitle"), string.Format(Loc.GetString("Vocab_ExportCompleteMsg"), ViewModel.Words.Count, Path.GetFileName(savedPath)));

            var exportCompleteTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var dialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_ExportCompleteTitle"),
                Content = string.Format(Loc.GetString("Vocab_ExportCompleteMsg"), ViewModel.Words.Count, savedPath),
                PrimaryButtonText = Loc.GetString("Export_OpenFile"),
                SecondaryButtonText = Loc.GetString("Export_OpenFolder"),
                CloseButtonText = Loc.GetString("Action_Close"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot,
                RequestedTheme = exportCompleteTheme
            };

            var res = await dialog.ShowAsyncSafe();
            if (res == ContentDialogResult.Primary && File.Exists(savedPath))
            {
                App.Current.Services.GetService<IShellLauncherService>()?.OpenExportedFile(savedPath);
            }
            else if (res == ContentDialogResult.Secondary && File.Exists(savedPath))
            {
                App.Current.Services.GetService<IShellLauncherService>()?.RevealInExplorer(savedPath);
            }
        }
    }

    private void ExportImportFlyout_Opening(object sender, object e)
    {
        var count = WordsListView?.SelectedItems?.Count ?? 0;
        if (ExportSelectedMenuItem != null)
        {
            ExportSelectedMenuItem.IsEnabled = count > 0;
            ExportSelectedMenuItem.Text = string.Format(Loc.GetString("Vocab_ExportSelected"), count);
        }
        if (ExportSelectedVocabOnlyMenuItem != null)
        {
            ExportSelectedVocabOnlyMenuItem.IsEnabled = count > 0;
            ExportSelectedVocabOnlyMenuItem.Text = string.Format(Loc.GetString("Vocab_ExportSelectedVocabOnly"), count);
        }
    }

    private async void ExportSelected_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var selectedWords = WordsListView?.SelectedItems?.OfType<WordDto>().ToList();
            if (selectedWords == null || selectedWords.Count == 0) return;

            var selectedIds = selectedWords.Select(w => w.Id).ToList();
            await PerformExportAsync(
                "csv",
                "CSV Vocabulary File",
                ".csv",
                (progress) => ViewModel.ExportToCsvAsync(selectedIds, progress));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void ExportSelectedVocabOnly_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var selectedWords = WordsListView?.SelectedItems?.OfType<WordDto>().ToList();
            if (selectedWords == null || selectedWords.Count == 0) return;

            var selectedIds = selectedWords.Select(w => w.Id).ToList();
            await PerformExportAsync(
                "csv",
                "CSV Vocabulary Only File",
                ".csv",
                (progress) => ViewModel.ExportVocabularyOnlyCsvAsync(selectedIds, progress));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ExportFailed"), ex.Message);
        }
    }

    private async void SmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Ensure we are on the UI thread before constructing ContentDialog.
            // Task.Yield() is unsafe here — it can resume on a thread-pool thread
            // if no SynchronizationContext is installed, causing RPC_E_WRONG_THREAD.
            await DispatcherQueue.EnsureOnUIThreadAsync();

            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;

            var dialog = new SmartImportDialog(format => ViewModel.GetSampleTemplate(format))
            {
                XamlRoot = xamlRoot
            };

            var res = await dialog.ShowAsyncSafe(xamlRoot);
            if (dialog.WasCommitted)
            {
                await Task.Delay(50);
                await DispatcherQueue.EnsureOnUIThreadAsync();

                try
                {
                    await ViewModel.LoadWordsAsync();
                    await ViewModel.LoadFiltersAsync();
                    await ViewModel.LoadContextUnitsAsync();
                    PopulateTopicFilterCombo();
                }
                catch (Exception reloadEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[VocabularyPage] Error reloading after import: {reloadEx.Message}");
                }

                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Progress_CompletedTitle"), Loc.GetString("SmartImport_CommitSuccess"));
            }
            else if (res == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(dialog.ContentToImport))
            {
                await ExecuteImportOperationAsync(dialog.ContentToImport, dialog.FileNameHint, dialog.ConflictResolution);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] SmartImport error: {ex}");
            // Log full details to crash.log so the exception can be diagnosed.
            Services.SafeDialogExtensions.LogSmartImportError("VocabularyPage", ex);
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Vocab_ImportFailed"), ex.Message);
        }
    }

    private async void ImportJson_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ShowImportDialogAsync("json");
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ImportFailed"), ex.Message);
        }
    }

    private async void ImportCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ShowImportDialogAsync("csv");
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ImportFailed"), ex.Message);
        }
    }

    private async void ImportTxt_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ShowImportDialogAsync("txt");
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Vocab_ImportFailed"), ex.Message);
        }
    }

    private async Task ShowImportDialogAsync(string format)
    {
        string fileExt = format.ToLowerInvariant() switch
        {
            "json" => ".json",
            "csv" => ".csv",
            _ => ".txt"
        };
        string filterName = format.ToLowerInvariant() switch
        {
            "json" => "JSON Files",
            "csv" => "CSV Files",
            _ => "TXT Files"
        };
        string? contentToImport = null;
        string? fileName = null;

        try
        {
            var picker = new FileOpenPicker();
            picker.SuggestedStartLocation = PickerLocationId.Desktop;
            picker.FileTypeFilter.Add(fileExt);

            var mainWindow = App.Current.MainWindow;
            if (mainWindow != null)
            {
                var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(mainWindow);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
            }

            var file = await picker.PickSingleFileAsync();
            await DispatcherQueue.EnsureOnUIThreadAsync();
            if (file != null)
            {
                var basicProps = await file.GetBasicPropertiesAsync();
                if (basicProps.Size > 20 * 1024 * 1024)
                {
                    await ShowErrorDialogAsync(Loc.GetString("Vocab_ImportFailed"), Loc.GetString("SmartImport_FileTooLarge"));
                    return;
                }

                fileName = file.Name;
                contentToImport = await Windows.Storage.FileIO.ReadTextAsync(file);
            }
            else
            {
                return; // User cancelled file picker cleanly
            }
        }
        catch
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(contentToImport))
        {
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var dialog = new SmartImportDialog(fmt => ViewModel.GetSampleTemplate(fmt))
            {
                XamlRoot = xamlRoot
            };
            dialog.LoadInitialContent(contentToImport, fileName ?? "imported_data");
            var res = await dialog.ShowAsyncSafe(xamlRoot);
            if (dialog.WasCommitted)
            {
                await Task.Delay(50);
                await DispatcherQueue.EnsureOnUIThreadAsync();

                try
                {
                    await ViewModel.LoadWordsAsync();
                    await ViewModel.LoadFiltersAsync();
                    await ViewModel.LoadContextUnitsAsync();
                    PopulateTopicFilterCombo();
                }
                catch (Exception reloadEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[VocabularyPage] Error reloading after import: {reloadEx.Message}");
                }

                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Progress_CompletedTitle"), Loc.GetString("SmartImport_CommitSuccess"));
            }
            else if (res == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(dialog.ContentToImport))
            {
                await ExecuteImportOperationAsync(dialog.ContentToImport, dialog.FileNameHint, dialog.ConflictResolution);
            }
        }
    }

    private async Task ExecuteImportOperationAsync(
        string contentToImport,
        string? fileNameHint,
        ImportConflictResolution conflictResolution)
    {
        await Task.Yield();

        var importTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
        var progressDialog = new OperationProgressDialog
        {
            Title = Loc.GetString("Progress_ImportingTitle"),
            XamlRoot = this.XamlRoot,
            RequestedTheme = importTheme
        };
        progressDialog.SetDeterminate(0, Loc.GetString("Progress_ReadingFile"), Loc.GetString("Progress_PleaseWait"));
        _ = progressDialog.ShowAsyncSafe();

        var progress = new Progress<ProgressReport>(report =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                progressDialog.SetDeterminate(report.Percent, report.Message, report.StepDetail);
            });
        });

        try
        {
            var importResult = await ViewModel.ImportSmartAsync(contentToImport, fileNameHint, conflictResolution, progress);
            await ViewModel.LoadWordsAsync();
            await ViewModel.LoadFiltersAsync();
            await ViewModel.LoadContextUnitsAsync();
            PopulateTopicFilterCombo();

            string summary;
            if (importResult.TotalUpdated > 0)
            {
                summary = string.Format(
                    Loc.GetString("Progress_SummaryFormatWithUpdated"),
                    importResult.TotalImported,
                    importResult.TotalUpdated,
                    importResult.TotalSkipped,
                    importResult.Errors.Count);
            }
            else
            {
                summary = string.Format(
                    Loc.GetString("Progress_SummaryFormat"),
                    importResult.TotalImported,
                    importResult.TotalSkipped,
                    importResult.Errors.Count);
            }

            progressDialog.SetCompleted(
                Loc.GetString("Progress_CompletedTitle"),
                summary,
                importResult.TotalImported + importResult.TotalUpdated,
                importResult.TotalSkipped,
                importResult.Errors.Count,
                Loc.GetString("Action_Close"));

            var severity = (importResult.TotalImported == 0 && importResult.TotalUpdated == 0 && importResult.Errors.Count > 0)
                ? InfoBarSeverity.Error
                : (importResult.Errors.Count > 0 || (importResult.TotalSkipped > 0 && importResult.TotalImported == 0 && importResult.TotalUpdated == 0))
                    ? InfoBarSeverity.Warning
                    : InfoBarSeverity.Success;

            var notifTitle = severity switch
            {
                InfoBarSeverity.Error => Loc.GetString("Vocab_ImportFailed"),
                InfoBarSeverity.Warning => Loc.GetString("Common_Warning"),
                _ => Loc.GetString("Progress_CompletedTitle")
            };

            ShowNotification(severity, notifTitle, summary);
        }
        catch (Exception ex)
        {
            progressDialog.SetError(
                Loc.GetString("Vocab_ImportFailed"),
                ex.Message,
                Loc.GetString("Action_Close"));

            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Vocab_ImportFailed"), ex.Message);
        }
    }



    private void RegisterShortcuts()
    {
        var sm = App.Current.Services.GetService<IShortcutManager>();
        if (sm == null) return;

        sm.RegisterPageShortcuts(typeof(VocabularyPage), new[]
        {
            new ShortcutDefinition
            {
                Id = "Vocab.AddWord",
                Gesture = new ShortcutGesture(ShortcutKey.N, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_TooltipAddWord",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = true,
                AllowWhenDialogActive = false,
                ExecuteAsync = () =>
                {
                    AddWordButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.EditWord",
                Gesture = new ShortcutGesture(ShortcutKey.E, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_TooltipEditWord",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedWord != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    EditWordButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.DeleteWord",
                Gesture = new ShortcutGesture(ShortcutKey.Delete, ShortcutModifiers.None),
                SecondaryGesture = new ShortcutGesture(ShortcutKey.D, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_TooltipDeleteWord",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => ViewModel.SelectedWord != null && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    DeleteWordButton_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.Refresh",
                Gesture = new ShortcutGesture(ShortcutKey.F5, ShortcutModifiers.None),
                SecondaryGesture = new ShortcutGesture(ShortcutKey.R, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_SearchPlaceholder",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => !ViewModel.IsLoading && !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = async () =>
                {
                    await ViewModel.LoadWordsAsync();
                }
            },
            new ShortcutDefinition
            {
                Id = "Vocab.SmartImport",
                Gesture = new ShortcutGesture(ShortcutKey.I, ShortcutModifiers.Control),
                Scope = ShortcutScope.Page,
                TargetPageType = typeof(VocabularyPage),
                DescriptionKey = "Vocab_SmartImport",
                Priority = ShortcutPriority.Page,
                AllowWhenTextInputFocused = false,
                AllowWhenDialogActive = false,
                CanExecute = () => !SafeDialogExtensions.IsDialogOpen,
                ExecuteAsync = () =>
                {
                    SmartImport_Click(this, new RoutedEventArgs());
                    return Task.CompletedTask;
                }
            }
        });
    }

    private void TestThisWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null)
        {
            var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
            navService.Navigate(typeof(TestPage), new[] { ViewModel.SelectedWord.Id });
        }
    }

    private void ReviewThisWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null)
        {
            var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
            navService.Navigate(typeof(ReviewPage), new[] { ViewModel.SelectedWord.Id });
        }
    }

    private async void MoveToStorageButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord != null)
        {
            var btn = sender as Button;
            if (btn != null) btn.IsEnabled = false;

            try
            {
                var storageService = App.GetScopeProviderFor(ViewModel).GetRequiredService<ILearningStorageService>();
                await storageService.MoveWordToStorageAsync(ViewModel.SelectedWord.Id, StorageAdditionReason.Manual);
                
                string toastMsg = string.Format(Loc.GetString("Storage_Toast_Added"), ViewModel.SelectedWord.Term);
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Nav_LearningStorage"), toastMsg);
                _toastService?.ShowSuccess(toastMsg, Loc.GetString("Nav_LearningStorage"));
            }
            catch (Exception ex)
            {
                ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Nav_LearningStorage"), ex.Message);
                _toastService?.ShowWarning(ex.Message, Loc.GetString("Nav_LearningStorage"));
            }
            finally
            {
                if (btn != null) btn.IsEnabled = true;
            }
        }
    }

    private void BtnViewList_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SwitchToListView();
        UpdateViewModeButtons();
        UpdateSelectionModeUI();
    }

    private void BtnViewUnits_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.SwitchToUnitView();
        UpdateViewModeButtons();
        UpdateSelectionModeUI();
    }

    private Microsoft.UI.Xaml.Media.Brush? GetThemeBrush(string key)
    {
        return Services.ThemeResourceHelper.GetThemeBrush(this, key);
    }

    private void UpdateViewModeButtons()
    {
        var cardBg = GetThemeBrush("CardBackgroundFillColorDefaultBrush");
        var cardStroke = GetThemeBrush("CardStrokeColorDefaultBrush");
        var accentText = GetThemeBrush("AccentTextFillColorPrimaryBrush");
        var secondaryText = GetThemeBrush("TextFillColorSecondaryBrush");
        var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplySegment(Button btn, bool isActive)
        {
            btn.Style = null;
            if (isActive)
            {
                if (cardBg != null) btn.Background = cardBg;
                if (cardStroke != null) btn.BorderBrush = cardStroke;
                btn.BorderThickness = new Thickness(1);
                if (accentText != null) btn.Foreground = accentText;
            }
            else
            {
                btn.Background = transparent;
                btn.BorderThickness = new Thickness(0);
                if (secondaryText != null) btn.Foreground = secondaryText;
            }
        }

        ApplySegment(BtnViewList, !ViewModel.IsUnitViewMode);
        ApplySegment(BtnViewUnits, ViewModel.IsUnitViewMode);
    }

    private async void ViewUnitWords_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
            {
                await ViewModel.FilterByUnitAsync(unit);

                // Sync TopicFilterCombo selection
                if (unit.Id == Guid.Empty)
                {
                    TopicFilterCombo.SelectedIndex = 0;
                }
                else
                {
                    for (int i = 0; i < TopicFilterCombo.Items.Count; i++)
                    {
                        if (TopicFilterCombo.Items[i] is ComboBoxItem cbi && cbi.Tag is Guid gid && gid == unit.Id)
                        {
                            TopicFilterCombo.SelectedIndex = i;
                            break;
                        }
                    }
                }

                UpdateViewModeButtons();
            }, nameof(ViewUnitWords_Click));
        }
    }

    private async void TestUnit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
        {
            if (unit.Words.Count > 0)
            {
                var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
                navService.Navigate(typeof(TestPage), unit.Words.Select(w => w.Id).ToList());
            }
            else
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ShowErrorDialogAsync(Loc.GetString("Vocab_NoWordsInUnitTitle"), string.Format(Loc.GetString("Vocab_NoWordsInUnitTestMsg"), unit.Name)), nameof(TestUnit_Click));
            }
        }
    }

    private async void ReviewUnit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
        {
            if (unit.Words.Count > 0)
            {
                var navService = App.Current.Services.GetRequiredService<Lexora.Presentation.Services.INavigationService>();
                navService.Navigate(typeof(ReviewPage), unit);
            }
            else
            {
                await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ShowErrorDialogAsync(Loc.GetString("Vocab_NoWordsInUnitTitle"), string.Format(Loc.GetString("Vocab_NoWordsInUnitReviewMsg"), unit.Name)), nameof(ReviewUnit_Click));
            }
        }
    }

    private async void AddTopicButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var dialog = new TopicEditorDialog
            {
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
            {
                try
                {
                    var created = await ViewModel.CreateTopicAsync(dialog.ResultDto);
                    PopulateTopicFilterCombo();
                    if (created != null)
                    {
                        ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), string.Format(Loc.GetString("Vocab_TopicAdded"), created.Name));
                    }
                }
                catch (Exception ex)
                {
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
                    await ShowErrorDialogAsync(Loc.GetString("Vocab_CreateTopicFailed"), ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] AddTopic error: {ex.Message}");
        }
    }

    private async void AddWordToUnit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
            {
                var xamlRoot = fe.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
                var themeService = App.Current.Services.GetService<IThemeService>();
                var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;
                var targetTopicId = unit.Id == Guid.Empty ? (Guid?)null : unit.Id;
                if (targetTopicId.HasValue && !ViewModel.AvailableTopics.Any(t => t.Id == targetTopicId.Value))
                {
                    ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Common_Warning"), Loc.GetString("Vocab_UnitNotFoundOrDeleted"));
                    await ViewModel.LoadContextUnitsAsync();
                    return;
                }

                var dialog = new WordEditorDialog(null, ViewModel.AvailableTopics, ViewModel.AvailableExamTags, preselectedTopicId: targetTopicId)
                {
                    XamlRoot = xamlRoot,
                    RequestedTheme = activeTheme
                };

                var soundFeedback = App.Current.Services.GetService<Lexora.Presentation.Services.ISoundFeedbackService>();
                soundFeedback?.PlaySoftTapSound();

                var result = await dialog.ShowAsyncSafe(xamlRoot);
                if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
                {
                    await ViewModel.SaveWordAsync(dialog.ResultDto);
                    PopulateTopicFilterCombo();
                    Bindings.Update();

                    CardSaveSuccessStoryboard.Begin();
                    soundFeedback?.PlayCardFlipSound();
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), string.Format(Loc.GetString("Vocab_Status_WordAdded"), dialog.ResultDto.Term));
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] AddWordToUnit error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_AddWord"), ex.Message);
        }
    }

    private async Task ShowErrorDialogAsync(string title, string message)
    {
        try
        {
            var xamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            if (xamlRoot == null) return;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var errTheme = themeService?.CurrentTheme ?? ElementTheme.Default;
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                CloseButtonText = Loc.GetString("Action_Close"),
                XamlRoot = xamlRoot,
                RequestedTheme = errTheme
            };
            await dialog.ShowAsyncSafe(xamlRoot);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] ShowErrorDialog error: {ex.Message}");
        }
    }

    private async void ClosestSuggestion_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Content is string suggestion)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.ApplyClosestSuggestionAsync(suggestion), nameof(ClosestSuggestion_Click));
        }
    }

    private async void SuggestionsListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is WordSuggestionItemDto suggestion)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.SelectSuggestedWordAsync(suggestion), nameof(SuggestionsListView_ItemClick));
        }
    }

    private void TopicMoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        var unit = btn.Tag as ContextUnitDto ?? btn.DataContext as ContextUnitDto;
        if (unit == null) return;

        var flyout = new MenuFlyout();

        if (unit.Id == Guid.Empty)
        {
            var itemInfo = new MenuFlyoutItem
            {
                Text = Loc.GetString("Vocab_CannotEditGeneral"),
                IsEnabled = false
            };
            flyout.Items.Add(itemInfo);
        }
        else
        {
            var itemEdit = new MenuFlyoutItem
            {
                Text = Loc.GetString("Vocab_EditTopic"),
                Icon = new FontIcon { Glyph = "\uE70F" }
            };
            itemEdit.Click += async (s, args) => await EditTopicAsync(unit);
            flyout.Items.Add(itemEdit);

            var itemDelete = new MenuFlyoutItem
            {
                Text = Loc.GetString("Vocab_DeleteTopic"),
                Icon = new FontIcon { Glyph = "\uE74D" }
            };
            itemDelete.Click += async (s, args) => await DeleteTopicWithConfirmationAsync(unit);
            flyout.Items.Add(itemDelete);
        }

        flyout.ShowAt(btn);
    }

    private async Task EditTopicAsync(ContextUnitDto unit)
    {
        try
        {
            var existingTopic = ViewModel.AvailableTopics.FirstOrDefault(t => t.Id == unit.Id)
                ?? new TopicDto(unit.Id, unit.Name, unit.Description, null, null);

            var xamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new TopicEditorDialog(existingTopic)
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
            {
                await ViewModel.UpdateTopicAsync(unit.Id, dialog.ResultDto);
                PopulateTopicFilterCombo();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Edit"), string.Format(Loc.GetString("Vocab_TopicUpdated"), dialog.ResultDto.Name));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] EditTopic error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Edit"), ex.Message);
        }
    }

    private async Task DeleteTopicWithConfirmationAsync(ContextUnitDto unit)
    {
        try
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_DeleteTopic"),
                Content = string.Format(Loc.GetString("Vocab_DeleteTopicConfirm"), unit.Name),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                await ViewModel.DeleteTopicAsync(unit.Id);
                await DispatcherQueue.EnsureOnUIThreadAsync();
                PopulateTopicFilterCombo();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Vocab_TopicDeleted"), unit.Name));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] DeleteTopic error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), ex.Message);
        }
    }

    private void VocabHelpButton_Click(object sender, RoutedEventArgs e)
    {
        VocabHelpTeachingTip.IsOpen = true;
    }

    private void OpenFullGuide_Click(object sender, RoutedEventArgs e)
    {
        VocabHelpTeachingTip.IsOpen = false;
        var tag = (sender as FrameworkElement)?.Tag?.ToString() ?? "Vocabulary";
        _navigationService.Navigate(typeof(HelpPage), tag);
    }
}

