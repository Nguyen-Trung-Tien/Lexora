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

public sealed partial class VocabularyPage
{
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
}
