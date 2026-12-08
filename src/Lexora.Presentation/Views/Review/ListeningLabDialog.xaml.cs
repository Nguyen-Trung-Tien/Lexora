using System.ComponentModel;
using System.Runtime.CompilerServices;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Presentation.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Lexora.Presentation.Views.Review;

public sealed partial class ListeningLabDialog : ContentDialog, INotifyPropertyChanged
{
    private readonly IPronunciationListeningLabService _labService;
    private readonly IAudioPlayerService? _audioService;

    public ILocalizationService Loc { get; }

    private ListeningDictationChallengeDto? _currentDictation;
    public ListeningDictationChallengeDto? CurrentDictation
    {
        get => _currentDictation;
        set
        {
            if (_currentDictation != value)
            {
                _currentDictation = value;
                OnPropertyChanged();
            }
        }
    }

    private MinimalPairChallengeDto? _currentPair;
    public MinimalPairChallengeDto? CurrentPair
    {
        get => _currentPair;
        set
        {
            if (_currentPair != value)
            {
                _currentPair = value;
                OnPropertyChanged();
            }
        }
    }

    private IReadOnlyList<AccentComparisonItemDto> _accentComparisonList = [];
    public IReadOnlyList<AccentComparisonItemDto> AccentComparisonList
    {
        get => _accentComparisonList;
        set
        {
            if (_accentComparisonList != value)
            {
                _accentComparisonList = value;
                OnPropertyChanged();
            }
        }
    }

    private IReadOnlyList<MinimalPairChallengeDto> _minimalPairsQueue = [];
    private int _pairIndex;
    private double _playbackRate = 1.0;

    public event PropertyChangedEventHandler? PropertyChanged;

    private int _selectedTabIndex = 0;

    public ListeningLabDialog(
        IPronunciationListeningLabService labService,
        ILocalizationService loc,
        IAudioPlayerService? audioService)
    {
        _labService = labService;
        Loc = loc;
        _audioService = audioService;

        InitializeComponent();
        Loaded += ListeningLabDialog_Loaded;
        ActualThemeChanged += ListeningLabDialog_ActualThemeChanged;
        Closed += ListeningLabDialog_Closed;
        Unloaded += ListeningLabDialog_Unloaded;
    }

    private void ListeningLabDialog_ActualThemeChanged(FrameworkElement sender, object args)
        => SelectTab(_selectedTabIndex);

    private void ListeningLabDialog_Closed(ContentDialog sender, ContentDialogClosedEventArgs args)
        => CleanupAudioAndHandlers();

    private void ListeningLabDialog_Unloaded(object sender, RoutedEventArgs e)
        => CleanupAudioAndHandlers();

    private void CleanupAudioAndHandlers()
    {
        _audioService?.Stop();
        Loaded -= ListeningLabDialog_Loaded;
        ActualThemeChanged -= ListeningLabDialog_ActualThemeChanged;
        Closed -= ListeningLabDialog_Closed;
        Unloaded -= ListeningLabDialog_Unloaded;
    }

    private async void ListeningLabDialog_Loaded(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            SelectTab(0);
            await LoadNextDictationAsync();
            await LoadMinimalPairsAsync();
            AccentComparisonList = await _labService.GetAccentComparisonListAsync();
        }, nameof(ListeningLabDialog_Loaded));
    }

    private void TabDictation_Click(object sender, RoutedEventArgs e) => SelectTab(0);
    private void TabMinimalPairs_Click(object sender, RoutedEventArgs e) => SelectTab(1);
    private void TabAccentCompare_Click(object sender, RoutedEventArgs e) => SelectTab(2);

    private void SelectTab(int index)
    {
        _selectedTabIndex = index;
        if (PanelDictation != null) PanelDictation.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (PanelMinimalPairs != null) PanelMinimalPairs.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        if (PanelAccentCompare != null) PanelAccentCompare.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

        var cardBg = ThemeResourceHelper.GetThemeBrush(this, "CardBackgroundFillColorDefaultBrush");
        var cardStroke = ThemeResourceHelper.GetThemeBrush(this, "CardStrokeColorDefaultBrush");
        var accentText = ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush");
        var secondaryText = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush");
        var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplyTab(Button? btn, bool isSelected)
        {
            if (btn == null) return;
            if (isSelected)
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

        ApplyTab(BtnTabDictation, index == 0);
        ApplyTab(BtnTabMinimalPairs, index == 1);
        ApplyTab(BtnTabAccentCompare, index == 2);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TAB 1: Dictation Lab
    // ─────────────────────────────────────────────────────────────────────────

    private bool _isSentenceMode = false;

    private void DictateWordMode_Click(object sender, RoutedEventArgs e)
    {
        _isSentenceMode = false;
        BtnDictateWord.Style = (Style)App.Current.Resources["AccentButtonStyle"];
        BtnDictateSentence.Style = (Style)App.Current.Resources["DefaultButtonStyle"];
        DictationInputBox.PlaceholderText = Loc.GetString("ListeningLab_TypeHeardWord");
        DictationDiffViewer?.Blocks.Clear();
        DictationWordDiffViewer?.Blocks.Clear();
        DictationWordDiffContainer.Visibility = Visibility.Collapsed;
        DictationResultPanel.Visibility = Visibility.Collapsed;
    }

    private void DictateSentenceMode_Click(object sender, RoutedEventArgs e)
    {
        _isSentenceMode = true;
        BtnDictateWord.Style = (Style)App.Current.Resources["DefaultButtonStyle"];
        BtnDictateSentence.Style = (Style)App.Current.Resources["AccentButtonStyle"];
        DictationInputBox.PlaceholderText = Loc.GetString("ListeningLab_TypeHeardSentence");
        DictationDiffViewer?.Blocks.Clear();
        DictationWordDiffViewer?.Blocks.Clear();
        DictationWordDiffContainer.Visibility = Visibility.Collapsed;
        DictationResultPanel.Visibility = Visibility.Collapsed;
    }

    private string GetCurrentAudioTarget()
    {
        if (CurrentDictation == null) return string.Empty;
        if (_isSentenceMode && !string.IsNullOrWhiteSpace(CurrentDictation.ExampleSentenceEn))
        {
            return CurrentDictation.ExampleSentenceEn;
        }
        return CurrentDictation.Term;
    }

    private async Task LoadNextDictationAsync()
    {
        DictationInputBox.Text = string.Empty;
        DictationDiffViewer?.Blocks.Clear();
        DictationWordDiffViewer?.Blocks.Clear();
        DictationWordDiffContainer.Visibility = Visibility.Collapsed;
        DictationResultPanel.Visibility = Visibility.Collapsed;
        CurrentDictation = await _labService.GetNextDictationChallengeAsync();
        if (CurrentDictation != null && _audioService != null)
        {
            await _audioService.PlayPronunciationAsync(GetCurrentAudioTarget(), "uk", _playbackRate);
        }
    }

    private async void PlayUkAudio_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentDictation == null || _audioService == null) return;
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => _audioService.PlayPronunciationAsync(GetCurrentAudioTarget(), "uk", _playbackRate), nameof(PlayUkAudio_Click));
    }

    private async void PlayUsAudio_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentDictation == null || _audioService == null) return;
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => _audioService.PlayPronunciationAsync(GetCurrentAudioTarget(), "us", _playbackRate), nameof(PlayUsAudio_Click));
    }

    private void SpeedComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SpeedComboBox?.SelectedItem is ComboBoxItem item &&
            double.TryParse(item.Tag?.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double speed))
        {
            _playbackRate = speed;
        }
    }

    private void DictationInputBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            EvaluateCurrentDictation();
        }
    }

    private void CheckDictation_Click(object sender, RoutedEventArgs e)
    {
        EvaluateCurrentDictation();
    }

    private void EvaluateCurrentDictation()
    {
        if (CurrentDictation == null) return;

        var expectedTarget = GetCurrentAudioTarget();

        var result = _labService.EvaluateDictation(
            DictationInputBox.Text,
            expectedTarget,
            CurrentDictation.PhoneticUk ?? CurrentDictation.PhoneticUs);

        DictationFeedbackText.Text = result.FeedbackMessage;
        DictationAccuracyText.Text = $"{result.AccuracyPercent}%";

        if (result.IsExactMatch)
        {
            DictationResultIcon.Glyph = "\uE73E"; // Checkmark
            DictationResultIcon.Foreground = (Brush)App.Current.Resources["SystemFillColorSuccessBrush"];
        }
        else if (result.LevenshteinDistance <= 2)
        {
            DictationResultIcon.Glyph = "\uE7BA"; // Warning
            DictationResultIcon.Foreground = (Brush)App.Current.Resources["SystemFillColorCautionBrush"];
        }
        else
        {
            DictationResultIcon.Glyph = "\uE711"; // Cross
            DictationResultIcon.Foreground = (Brush)App.Current.Resources["SystemFillColorCriticalBrush"];
        }

        DictationRevealedTerm.Text = CurrentDictation.Term;
        DictationRevealedPhonetic.Text = CurrentDictation.PhoneticUk ?? CurrentDictation.PhoneticUs ?? string.Empty;
        DictationRevealedMeaning.Text = CurrentDictation.DefinitionVi;
        DictationRevealedExample.Text = CurrentDictation.ExampleSentenceEn ?? string.Empty;

        RenderDiff(result.DiffTokens);
        RenderWordDiff(result);

        DictationResultPanel.Visibility = Visibility.Visible;
    }

    private void RenderWordDiff(DictationEvaluationResultDto result)
    {
        if (DictationWordDiffContainer == null || DictationWordDiffViewer == null) return;
        DictationWordDiffViewer.Blocks.Clear();

        if (result.WordDiffTokens is not { Count: > 0 } || (result.TotalWords <= 1 && !_isSentenceMode))
        {
            DictationWordDiffContainer.Visibility = Visibility.Collapsed;
            return;
        }

        if (DictationWordMatchSummaryText != null)
        {
            DictationWordMatchSummaryText.Text = string.Format(
                Loc.GetString("ListeningLab_WordsMatchedFormat"),
                result.MatchedWords,
                result.TotalWords,
                result.WordAccuracyPercent);
        }

        var paragraph = new Microsoft.UI.Xaml.Documents.Paragraph();
        var successBrush = (Brush)App.Current.Resources["SystemFillColorSuccessBrush"];
        var criticalBrush = (Brush)App.Current.Resources["SystemFillColorCriticalBrush"];
        var cautionBrush = (Brush)App.Current.Resources["SystemFillColorCautionBrush"];

        bool first = true;
        foreach (var token in result.WordDiffTokens)
        {
            if (!first)
            {
                paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "  " });
            }
            first = false;

            switch (token.Type)
            {
                case DictationDiffType.Correct:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = token.Text,
                        Foreground = successBrush,
                        FontWeight = Microsoft.UI.Text.FontWeights.Bold
                    });
                    break;

                case DictationDiffType.Incorrect:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = token.Text,
                        Foreground = criticalBrush,
                        TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough
                    });
                    if (!string.IsNullOrEmpty(token.Expected))
                    {
                        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                        {
                            Text = $" → {token.Expected}",
                            Foreground = successBrush,
                            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                        });
                    }
                    break;

                case DictationDiffType.Missing:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = $"[{token.Text}]",
                        Foreground = cautionBrush,
                        FontStyle = Windows.UI.Text.FontStyle.Italic
                    });
                    break;

                case DictationDiffType.Extra:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = token.Text,
                        Foreground = criticalBrush,
                        TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough
                    });
                    break;
            }
        }

        DictationWordDiffViewer.Blocks.Add(paragraph);
        DictationWordDiffContainer.Visibility = Visibility.Visible;
    }

    private void RenderDiff(IReadOnlyList<DictationDiffTokenDto>? tokens)
    {
        if (DictationDiffViewer == null) return;
        DictationDiffViewer.Blocks.Clear();

        if (tokens == null || tokens.Count == 0) return;

        var paragraph = new Microsoft.UI.Xaml.Documents.Paragraph();

        var successBrush = (Brush)App.Current.Resources["SystemFillColorSuccessBrush"];
        var criticalBrush = (Brush)App.Current.Resources["SystemFillColorCriticalBrush"];
        var cautionBrush = (Brush)App.Current.Resources["SystemFillColorCautionBrush"];

        foreach (var token in tokens)
        {
            switch (token.Type)
            {
                case DictationDiffType.Correct:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = token.Text,
                        Foreground = successBrush,
                        FontWeight = Microsoft.UI.Text.FontWeights.Bold
                    });
                    break;

                case DictationDiffType.Incorrect:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = token.Text,
                        Foreground = criticalBrush,
                        TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough
                    });
                    if (!string.IsNullOrEmpty(token.Expected))
                    {
                        paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                        {
                            Text = $"({token.Expected})",
                            Foreground = successBrush,
                            FontSize = 13
                        });
                    }
                    break;

                case DictationDiffType.Missing:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = $"[{token.Text}]",
                        Foreground = cautionBrush,
                        FontStyle = Windows.UI.Text.FontStyle.Italic
                    });
                    break;

                case DictationDiffType.Extra:
                    paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run
                    {
                        Text = token.Text,
                        Foreground = criticalBrush,
                        TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough
                    });
                    break;
            }
        }

        DictationDiffViewer.Blocks.Add(paragraph);
    }

    private async void NextDictation_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => LoadNextDictationAsync(), nameof(NextDictation_Click));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TAB 2: Minimal Pairs
    // ─────────────────────────────────────────────────────────────────────────

    private async Task LoadMinimalPairsAsync()
    {
        _minimalPairsQueue = await _labService.GetMinimalPairChallengesAsync(8);
        _pairIndex = 0;
        DisplayCurrentPair();
    }

    private void DisplayCurrentPair()
    {
        PairFeedbackPanel.Visibility = Visibility.Collapsed;
        ResetChoiceButtonsStyle();

        if (_minimalPairsQueue.Count > 0)
        {
            CurrentPair = _minimalPairsQueue[_pairIndex % _minimalPairsQueue.Count];
        }
    }

    private async void PlayPairPrompt_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentPair == null || _audioService == null) return;
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => _audioService.PlayPronunciationAsync(CurrentPair.TargetWord, "uk", _playbackRate), nameof(PlayPairPrompt_Click));
    }

    private void ChoiceA_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentPair == null) return;
        EvaluatePairChoice(CurrentPair.WordA, BtnChoiceA, BtnChoiceB);
    }

    private void ChoiceB_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentPair == null) return;
        EvaluatePairChoice(CurrentPair.WordB, BtnChoiceB, BtnChoiceA);
    }

    private void EvaluatePairChoice(string selectedWord, Button selectedBtn, Button otherBtn)
    {
        if (CurrentPair == null) return;

        bool isCorrect = string.Equals(selectedWord, CurrentPair.TargetWord, StringComparison.OrdinalIgnoreCase);

        if (isCorrect)
        {
            PairFeedbackIcon.Glyph = "\uE73E";
            PairFeedbackIcon.Foreground = (Brush)App.Current.Resources["SystemFillColorSuccessBrush"];
            PairFeedbackText.Text = string.Format(Loc.GetString("ListeningLab_PairCorrectFormat"), CurrentPair.TargetWord, CurrentPair.TargetPhonetic);
        }
        else
        {
            PairFeedbackIcon.Glyph = "\uE711";
            PairFeedbackIcon.Foreground = (Brush)App.Current.Resources["SystemFillColorCriticalBrush"];
            PairFeedbackText.Text = string.Format(Loc.GetString("ListeningLab_PairIncorrectFormat"), CurrentPair.TargetWord, CurrentPair.TargetPhonetic);
        }

        PairFeedbackPanel.Visibility = Visibility.Visible;
    }

    private void ResetChoiceButtonsStyle()
    {
        BtnChoiceA.ClearValue(Button.BorderBrushProperty);
        BtnChoiceA.ClearValue(Button.BorderThicknessProperty);
        BtnChoiceB.ClearValue(Button.BorderBrushProperty);
        BtnChoiceB.ClearValue(Button.BorderThicknessProperty);
    }

    private void NextPair_Click(object sender, RoutedEventArgs e)
    {
        _pairIndex++;
        DisplayCurrentPair();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TAB 3: Accent Comparison
    // ─────────────────────────────────────────────────────────────────────────

    private async void PlayUkItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string term && _audioService != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => _audioService.PlayPronunciationAsync(term, "uk", _playbackRate), nameof(PlayUkItem_Click));
        }
    }

    private async void PlayUsItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string term && _audioService != null)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => _audioService.PlayPronunciationAsync(term, "us", _playbackRate), nameof(PlayUsItem_Click));
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
