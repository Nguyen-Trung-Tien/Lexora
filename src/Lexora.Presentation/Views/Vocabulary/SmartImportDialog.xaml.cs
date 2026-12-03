using System.Collections.ObjectModel;
using System.Text;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Application.Services;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Domain.Enums;

namespace Lexora.Presentation.Views.Vocabulary;

public class SmartImportPreviewItem : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    private bool _isSelected = true;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public int RowNumber { get; set; }
    public string Term { get; set; } = string.Empty;
    private string? _partOfSpeech;
    public string? PartOfSpeech
    {
        get => _partOfSpeech;
        set
        {
            if (SetProperty(ref _partOfSpeech, value))
            {
                OnPropertyChanged(nameof(HasPartOfSpeech));
            }
        }
    }
    public bool HasPartOfSpeech => !string.IsNullOrWhiteSpace(PartOfSpeech);
    public string Meaning { get; set; } = string.Empty;
    public string? Pronunciation { get; set; }
    public bool HasPronunciation => !string.IsNullOrWhiteSpace(Pronunciation);
    public string? ExampleSentence { get; set; }
    public bool HasExample => !string.IsNullOrWhiteSpace(ExampleSentence);
    public string? ExampleTranslation { get; set; }
    public string? TopicName { get; set; }
    public bool HasTopic => !string.IsNullOrWhiteSpace(TopicName);
    public string? CefrLevel { get; set; }
    public bool HasCefrLevel => !string.IsNullOrWhiteSpace(CefrLevel) && CefrLevel != "None" && CefrLevel != "0";
    public string? ExamType { get; set; }
    public bool HasExamType => !string.IsNullOrWhiteSpace(ExamType);
    public bool HasMetadataRow => HasTopic || HasExamType || HasExample;

    public bool IsDuplicate { get; set; }
    public bool IsValid { get; set; }
    public string? ValidationMessage { get; set; }
    public bool HasValidationMessage => !string.IsNullOrWhiteSpace(ValidationMessage);

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    private Brush? _statusBackgroundBrush;
    public Brush? StatusBackgroundBrush
    {
        get => _statusBackgroundBrush;
        set => SetProperty(ref _statusBackgroundBrush, value);
    }

    private Brush? _statusBorderBrush;
    public Brush? StatusBorderBrush
    {
        get => _statusBorderBrush;
        set => SetProperty(ref _statusBorderBrush, value);
    }

    private Brush? _statusForegroundBrush;
    public Brush? StatusForegroundBrush
    {
        get => _statusForegroundBrush;
        set => SetProperty(ref _statusForegroundBrush, value);
    }

    public SmartImportItemDto OriginalDto { get; set; } = null!;
}

public sealed partial class SmartImportDialog : ContentDialog
{
    private IServiceScope? _scope;
    private readonly Func<string, string>? _sampleProvider;
    private readonly bool _isGrammarMode;
    private readonly bool _isHomophoneMode;
    private readonly ILocalizationService _loc;
    private readonly IExportImportService _exportImportService;
    private readonly IGrammarExportImportService? _grammarExportImportService;
    private readonly IHomophoneExportImportService? _homophoneExportImportService;

    private readonly ObservableCollection<SmartImportPreviewItem> _previewItems = new();
    private readonly ObservableCollection<SmartImportPreviewItem> _currentPagePreviewItems = new();
    private const int PreviewPageSize = 50;
    private int _previewCurrentPage = 1;
    private int PreviewTotalPages => Math.Max(1, (int)Math.Ceiling((double)_previewItems.Count / PreviewPageSize));
    private CancellationTokenSource? _importCts;
    private SmartImportAnalysisResultDto? _analysisResult;
    private bool _isImporting;
    private DataFormat? _manualFormatOverride;

    public string? ContentToImport { get; private set; }
    public string? FileNameHint { get; private set; }
    public ImportConflictResolution ConflictResolution => RadioConflictOverwrite.IsChecked == true
        ? ImportConflictResolution.Overwrite
        : ImportConflictResolution.Skip;
    public DataFormat DetectedFormat { get; private set; } = DataFormat.Unknown;

    public bool WasCommitted { get; private set; }
    public SmartImportCommitResultDto? CommitResult { get; private set; }

    public SmartImportDialog(Func<string, string>? sampleProvider = null, bool isGrammarMode = false, bool isHomophoneMode = false)
    {
        _sampleProvider = sampleProvider;
        _isGrammarMode = isGrammarMode;
        _isHomophoneMode = isHomophoneMode;

        try
        {
            _scope = App.Current.Services.CreateScope();
            _loc = _scope.ServiceProvider.GetRequiredService<ILocalizationService>();
            _exportImportService = _scope.ServiceProvider.GetRequiredService<IExportImportService>();
            _grammarExportImportService = _scope.ServiceProvider.GetService<IGrammarExportImportService>();
            _homophoneExportImportService = _scope.ServiceProvider.GetService<IHomophoneExportImportService>();
        }
        catch
        {
            _loc = App.Current.Services.GetRequiredService<ILocalizationService>();
            _exportImportService = App.Current.Services.GetRequiredService<IExportImportService>();
            _grammarExportImportService = App.Current.Services.GetService<IGrammarExportImportService>();
            _homophoneExportImportService = App.Current.Services.GetService<IHomophoneExportImportService>();
        }

        InitializeComponent();

        Closing += (s, args) =>
        {
            if (_isImporting)
            {
                args.Cancel = true;
            }
        };

        Unloaded += (s, e) =>
        {
            try
            {
                if (_importCts != null)
                {
                    _importCts.Cancel();
                    _importCts.Dispose();
                    _importCts = null;
                }
                _scope?.Dispose();
                _scope = null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SmartImportDialog] Unloaded cleanup: {ex.Message}");
            }
        };

        // Sync theme from the main window so the dialog renders correctly in both Light and Dark mode.
        var rootTheme = (App.Current.MainWindow?.Content as FrameworkElement)?.ActualTheme;
        if (rootTheme.HasValue && rootTheme.Value != ElementTheme.Default)
        {
            RequestedTheme = rootTheme.Value;
        }

        CloseButtonText = string.Empty;
        PrimaryButtonText = string.Empty;
        SecondaryButtonText = string.Empty;

        KeyDown += (s, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape)
            {
                if (_isImporting)
                {
                    _importCts?.Cancel();
                    BtnFooterCancel.IsEnabled = false;
                    TextImportProgressMessage.Text = _loc.GetString("SmartImport_Cancelling");
                }
                else
                {
                    this.HideSafe();
                }
                e.Handled = true;
            }
        };

        // Defer visual-tree-dependent initialisation to the Loaded event so that
        // ThemeResourceHelper can resolve ActualTheme from the live visual tree
        // and named elements are guaranteed to exist.
        Loaded += OnDialogLoaded;
    }

    private void ShowInfoBar(InfoBarSeverity severity, string message, string? title = null)
    {
        DialogInfoBar.Severity = severity;
        DialogInfoBar.Title = title ?? string.Empty;
        DialogInfoBar.Message = message;
        DialogInfoBar.IsOpen = true;
    }

    private void HideInfoBar()
    {
        DialogInfoBar.IsOpen = false;
    }

    public void LoadInitialContent(string content, string fileName)
    {
        ContentToImport = content;
        FileNameHint = fileName;
        DetectedFormat = SmartContentDetector.DetectFormat(content, fileName);
    }

    private void OnDialogLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnDialogLoaded;
        try
        {
            ApplyLocalization();
            UpdateMode(true);
            UpdateDetectionBadge();
            if (!string.IsNullOrWhiteSpace(ContentToImport))
            {
                TextSelectedFile.Text = string.Format(_loc.GetString("SmartImport_SelectedFile"), FileNameHint ?? "—");
                TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush");
                BtnAnalyzeNext.IsEnabled = DetectedFormat != DataFormat.Unknown;
            }
            GoToStep(1);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SmartImportDialog] OnDialogLoaded error: {ex.Message}");
        }
    }

    private static Style? GetResourceStyle(string key)
    {
        if (App.Current.Resources.TryGetValue(key, out var res) && res is Style style)
        {
            return style;
        }
        foreach (var md in App.Current.Resources.MergedDictionaries)
        {
            if (md.TryGetValue(key, out var mdRes) && mdRes is Style mdStyle)
            {
                return mdStyle;
            }
        }
        return null;
    }

    private void ApplyLocalization()
    {
        if (_isHomophoneMode)
        {
            Title = _loc.GetString("Homophones_SmartImport_Title");
            SubtitleText.Text = _loc.GetString("Homophones_SmartImport_Subtitle");
            TextAnalyzeNext.Text = _loc.GetString("Homophones_SmartImport_AnalyzeBtn");
        }
        else if (_isGrammarMode)
        {
            Title = _loc.GetString("Grammar_SmartImport_Title");
            SubtitleText.Text = _loc.GetString("Grammar_SmartImport_Subtitle");
            TextAnalyzeNext.Text = _loc.GetString("Grammar_SmartImport_AnalyzeBtn");
        }
        else
        {
            Title = _loc.GetString("SmartImport_Title");
            SubtitleText.Text = _loc.GetString("SmartImport_Subtitle");
            TextAnalyzeNext.Text = _loc.GetString("SmartImport_AnalyzeBtn");
        }

        TextModeFile.Text = _loc.GetString("SmartImport_TabFile");
        TextModePaste.Text = _loc.GetString("SmartImport_TabPaste");
        TextBrowseFile.Text = _loc.GetString("SmartImport_BrowseFile");
        TextSelectedFile.Text = string.Format(_loc.GetString("SmartImport_SelectedFile"), "—");
        InputTextBox.PlaceholderText = _loc.GetString("SmartImport_PastePlaceholder");
        TextPasteClipboard.Text = _loc.GetString("SmartImport_PasteFromClipboard");
        TextViewSample.Text = _loc.GetString("SmartImport_ViewSample");
        TextConflictTitle.Text = _loc.GetString("SmartImport_ConflictTitle");
        RadioConflictSkip.Content = _loc.GetString("SmartImport_ConflictSkip");
        RadioConflictOverwrite.Content = _loc.GetString("SmartImport_ConflictOverwrite");
        ToolTipService.SetToolTip(RadioConflictSkip, _loc.GetString("SmartImport_ConflictSkipTooltip"));
        ToolTipService.SetToolTip(RadioConflictOverwrite, _loc.GetString("SmartImport_ConflictOverwriteTooltip"));

        TextMetricTotalLabel.Text = _loc.GetString("SmartImport_MetricTotal");
        TextMetricValidLabel.Text = _loc.GetString("SmartImport_MetricValid");
        TextMetricDuplicatesLabel.Text = _loc.GetString("SmartImport_MetricDuplicates");
        TextMetricErrorsLabel.Text = _loc.GetString("SmartImport_MetricErrors");

        Step1Text.Text = _loc.GetString("SmartImport_Step1_Source");
        Step2Text.Text = _loc.GetString("SmartImport_Step2_Preview");
        Step3Text.Text = _loc.GetString("SmartImport_Step3_Results");
        TextFooterBack.Text = _loc.GetString("SmartImport_BackBtn");
        TextFooterCancel.Text = _loc.GetString("Action_Cancel");
        ChkSelectAll.Content = _loc.GetString("SmartImport_SelectAll");
        TextCommitImport.Text = string.Format(_loc.GetString("SmartImport_CommitBtn"), 0);
        TextImportProgressMessage.Text = _loc.GetString("SmartImport_Importing");
        MenuItemSampleJson.Text = _loc.GetString("SmartImport_SampleJson");
        MenuItemSampleCsv.Text = _loc.GetString("SmartImport_SampleCsv");
        MenuItemSampleTxt.Text = _loc.GetString("SmartImport_SampleTxt");
        TextDone.Text = _loc.GetString("SmartImport_DoneBtn");
        TextInsertSampleQuick.Text = _loc.GetString("SmartImport_InsertSample");
        TextClearPasteBtn.Text = _loc.GetString("SmartImport_ClearQuick");
        MenuSampleJsonQuick.Text = _loc.GetString("SmartImport_SampleJson");
        MenuSampleCsvQuick.Text = _loc.GetString("SmartImport_SampleCsv");
        MenuSampleTxtQuick.Text = _loc.GetString("SmartImport_SampleTxt");
        ToolTipService.SetToolTip(BtnClearPaste, _loc.GetString("SmartImport_ClearPaste"));
        ToolTipService.SetToolTip(BtnInsertSampleQuick, _loc.GetString("SmartImport_InsertSample"));
        ToolTipService.SetToolTip(BtnFooterCancel, _loc.GetString("Action_Cancel"));
        ToolTipService.SetToolTip(BtnFooterBack, _loc.GetString("SmartImport_BackBtn"));
        ToolTipService.SetToolTip(BtnCommitImport, string.Format(_loc.GetString("SmartImport_CommitBtn"), 0));
        TextDropHint.Text = _loc.GetString("SmartImport_DragDropHint");
        TextModePasteHeader.Text = _loc.GetString("SmartImport_InputDataLabel");
        TextCancelImport.Text = _loc.GetString("Action_Cancel");

        ToolTipService.SetToolTip(BtnPreviewFirstPage, _loc.GetString("Vocab_FirstPage"));
        ToolTipService.SetToolTip(BtnPreviewPrevPage, _loc.GetString("Vocab_PrevPage"));
        ToolTipService.SetToolTip(BtnPreviewNextPage, _loc.GetString("Vocab_NextPage"));
        ToolTipService.SetToolTip(BtnPreviewLastPage, _loc.GetString("Vocab_LastPage"));

        TextReportTitle.Text = _loc.GetString("SmartImport_CommitSuccess");
        TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), 0);
        TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), 0);
        TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), 0);
        TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), 0);
    }

    private void GoToStep(int step)
    {
        HideInfoBar();

        var accentBrush = ThemeResourceHelper.GetThemeBrush(this, "AccentFillColorDefaultBrush");
        var layerBrush = ThemeResourceHelper.GetThemeBrush(this, "LayerFillColorDefaultBrush");
        var accentText = ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush");
        var subtleText = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush");
        var onAccentText = ThemeResourceHelper.GetThemeBrush(this, "TextOnAccentFillColorPrimaryBrush");

        PanelStep1.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
        PanelStep2.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        PanelStep3.Visibility = step == 3 ? Visibility.Visible : Visibility.Collapsed;

        FrameworkElement activePanel = step switch
        {
            2 => PanelStep2,
            3 => PanelStep3,
            _ => PanelStep1
        };
        AnimationHelper.PlayEntranceFadeSlide(activePanel, 8f, 180);

        // Step 1 Indicator
        Step1NumberBorder.Background = step >= 1 ? accentBrush : layerBrush;
        Step1Text.Foreground = step >= 1 ? accentText : subtleText;

        // Step 2 Indicator
        Step2NumberBorder.Background = step >= 2 ? accentBrush : layerBrush;
        Step2NumberText.Foreground = step >= 2 ? onAccentText : subtleText;
        Step2Text.Foreground = step >= 2 ? accentText : subtleText;

        // Step 3 Indicator
        Step3NumberBorder.Background = step == 3 ? accentBrush : layerBrush;
        Step3NumberText.Foreground = step == 3 ? onAccentText : subtleText;
        Step3Text.Foreground = step == 3 ? accentText : subtleText;

        // Footer Contextual Navigation
        FooterStep1Left.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
        FooterStep2Left.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        FooterStep3Left.Visibility = step == 3 ? Visibility.Visible : Visibility.Collapsed;

        BtnAnalyzeNext.Visibility = step == 1 ? Visibility.Visible : Visibility.Collapsed;
        BtnCommitImport.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        BtnFooterBack.Visibility = step == 2 ? Visibility.Visible : Visibility.Collapsed;
        TextFooterBack.Text = _loc.GetString("SmartImport_BackBtn");
        BtnFooterCancel.Visibility = (step < 3 || _isImporting) ? Visibility.Visible : Visibility.Collapsed;
        BtnFooterCancel.IsEnabled = true;
        BtnDone.Visibility = (step == 3 && !_isImporting) ? Visibility.Visible : Visibility.Collapsed;

        if (step == 1)
        {
            UpdateFooterFormatBadge();
            BtnAnalyzeNext.IsEnabled = !string.IsNullOrWhiteSpace(ContentToImport) && DetectedFormat != DataFormat.Unknown;
        }
        else if (step == 2)
        {
            UpdateSelectionCount();
        }
    }

    private void UpdateFooterFormatBadge()
    {
        var accentBrush = ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush");
        var successBrush = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush");
        var cautionBrush = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBrush");

        string overrideSuffix = _manualFormatOverride.HasValue ? " (Thủ công)" : "";

        switch (DetectedFormat)
        {
            case DataFormat.Json:
                FooterFormatIcon.Glyph = "\uE73E";
                FooterFormatIcon.Foreground = successBrush;
                FooterFormatText.Text = $"JSON{overrideSuffix}";
                break;
            case DataFormat.Csv:
                FooterFormatIcon.Glyph = "\uE73E";
                FooterFormatIcon.Foreground = successBrush;
                FooterFormatText.Text = $"CSV{overrideSuffix}";
                break;
            case DataFormat.Txt:
                FooterFormatIcon.Glyph = "\uE73E";
                FooterFormatIcon.Foreground = accentBrush;
                FooterFormatText.Text = $"TXT / TSV{overrideSuffix}";
                break;
            default:
                FooterFormatIcon.Glyph = "\uE946";
                FooterFormatIcon.Foreground = cautionBrush;
                FooterFormatText.Text = _loc.GetString("SmartImport_FormatUnknown");
                break;
        }
    }

    private void BtnFooterBack_Click(object sender, RoutedEventArgs e)
    {
        HideInfoBar();
        if (PanelStep3.Visibility == Visibility.Visible)
        {
            BtnReportBack_Click(sender, e);
        }
        else if (PanelStep2.Visibility == Visibility.Visible)
        {
            BtnBackToStep1_Click(sender, e);
        }
    }

    private void BtnFooterCancel_Click(object sender, RoutedEventArgs e)
    {
        if (_isImporting)
        {
            _importCts?.Cancel();
            BtnFooterCancel.IsEnabled = false;
            TextImportProgressMessage.Text = _loc.GetString("SmartImport_Cancelling");
        }
        else
        {
            this.HideSafe();
        }
    }

    private void BtnReportBack_Click(object sender, RoutedEventArgs e)
    {
        HideInfoBar();
        GoToStep(2);
    }

    private void UpdateMode(bool isFileMode)
    {
        var accentStyle = GetResourceStyle("AccentButtonStyle") ?? GetResourceStyle("LexoraAccentButtonStyle");
        var defaultStyle = GetResourceStyle("DefaultButtonStyle");

        if (isFileMode)
        {
            PanelFile.Visibility = Visibility.Visible;
            PanelPaste.Visibility = Visibility.Collapsed;
            if (accentStyle != null) BtnModeFile.Style = accentStyle;
            if (defaultStyle != null) BtnModePaste.Style = defaultStyle;
            ContentToImport = !string.IsNullOrEmpty(FileNameHint) ? ContentToImport : string.Empty;
        }
        else
        {
            PanelFile.Visibility = Visibility.Collapsed;
            PanelPaste.Visibility = Visibility.Visible;
            if (defaultStyle != null) BtnModeFile.Style = defaultStyle;
            if (accentStyle != null) BtnModePaste.Style = accentStyle;
            ContentToImport = InputTextBox?.Text ?? string.Empty;
            UpdatePasteStats();
        }
        EvaluateContent();
    }

    private void BtnModeFile_Click(object sender, RoutedEventArgs e) => UpdateMode(true);
    private void BtnModePaste_Click(object sender, RoutedEventArgs e) => UpdateMode(false);
}
