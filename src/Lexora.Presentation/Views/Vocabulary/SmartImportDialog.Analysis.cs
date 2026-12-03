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

public sealed partial class SmartImportDialog
{
    private async void BtnAnalyzeNext_Click(object sender, RoutedEventArgs e)
    {
        HideInfoBar();

        if (PanelPaste.Visibility == Visibility.Visible)
        {
            ContentToImport = InputTextBox.Text;
        }

        if (string.IsNullOrWhiteSpace(ContentToImport))
        {
            TextFormatBadge.Text = _loc.GetString("SmartImport_NoContent");
            IconFormatBadge.Glyph = "\uEA39";
            IconFormatBadge.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
            ShowInfoBar(InfoBarSeverity.Warning, _loc.GetString("SmartImport_NoContent"));
            return;
        }

        if (DetectedFormat == DataFormat.Unknown)
        {
            TextFormatBadge.Text = _loc.GetString("SmartImport_FormatUnknown");
            IconFormatBadge.Glyph = "\uEA39";
            IconFormatBadge.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
            ShowInfoBar(InfoBarSeverity.Warning, _loc.GetString("SmartImport_FormatUnknown"));
            return;
        }

        if (_isHomophoneMode)
        {
            if (_homophoneExportImportService == null)
            {
                TextFormatBadge.Text = _loc.GetString("Homophones_ServiceNotAvailable");
                ShowInfoBar(InfoBarSeverity.Error, _loc.GetString("Homophones_ServiceNotAvailable"));
                return;
            }

            if (_isImporting) return;
            _isImporting = true;
            BtnAnalyzeNext.IsEnabled = false;
            GoToStep(3);
            PanelImportProgress.Visibility = Visibility.Visible;
            PanelImportReport.Visibility = Visibility.Collapsed;
            BtnFooterCancel.Visibility = Visibility.Visible;
            BtnFooterCancel.IsEnabled = true;
            BtnFooterBack.Visibility = Visibility.Collapsed;
            BtnDone.Visibility = Visibility.Collapsed;

            _importCts?.Dispose();
            _importCts = new CancellationTokenSource();
            BtnCancelImport.IsEnabled = true;

            try
            {
                var content = ContentToImport;
                var fileHint = FileNameHint;
                var cr = ConflictResolution;
                var token = _importCts.Token;

                var analysis = await Task.Run(async () => await _homophoneExportImportService.AnalyzeImportAsync(content, fileHint, token));
                var commitReq = new SmartHomophoneCommitRequestDto
                {
                    GroupsToCommit = analysis.PreviewItems.Where(p => p.IsValid).Select(p => p.RawGroup).ToList(),
                    ConflictResolution = cr
                };
                var importResult = await Task.Run(async () => await _homophoneExportImportService.CommitImportAsync(commitReq, token));

                await DispatcherQueue.EnsureOnUIThreadAsync();

                WasCommitted = true;
                PanelImportProgress.Visibility = Visibility.Collapsed;
                PanelImportReport.Visibility = Visibility.Visible;

                IconReportStatus.Glyph = "\uE73E";
                IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush");
                TextReportTitle.Text = _loc.GetString("SmartImport_CommitSuccess");

                TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), importResult.TotalImported);
                TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), importResult.TotalUpdated);
                TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), importResult.TotalSkipped);
                TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), importResult.Errors.Count);
                BtnFooterBack.Visibility = importResult.Errors.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                TextFooterBack.Text = _loc.GetString("SmartImport_ReportBack");
                BtnDone.Visibility = Visibility.Visible;
                BtnDone.IsEnabled = true;
                BtnFooterCancel.Visibility = Visibility.Collapsed;
            }
            catch (OperationCanceledException)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                PanelImportProgress.Visibility = Visibility.Collapsed;
                PanelImportReport.Visibility = Visibility.Visible;
                IconReportStatus.Glyph = "\uE711";
                IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBrush");
                TextReportTitle.Text = _loc.GetString("SmartImport_CancelledTitle");
                TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), 0);
                TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), 0);
                TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), 0);
                TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), 0);
                BtnFooterBack.Visibility = Visibility.Visible;
                TextFooterBack.Text = _loc.GetString("SmartImport_ReportBack");
                BtnDone.Visibility = Visibility.Visible;
                BtnDone.IsEnabled = true;
                BtnFooterCancel.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                PanelImportProgress.Visibility = Visibility.Collapsed;
                PanelImportReport.Visibility = Visibility.Visible;
                IconReportStatus.Glyph = "\uEA39";
                IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                TextReportTitle.Text = string.Format(_loc.GetString("SmartImport_ErrorTitleFormat"), errorMsg);
                TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), 0);
                TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), 0);
                TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), 0);
                TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), 1);
                ShowInfoBar(InfoBarSeverity.Error, errorMsg, _loc.GetString("Common_Error"));
                BtnFooterBack.Visibility = Visibility.Visible;
                TextFooterBack.Text = _loc.GetString("SmartImport_ReportBack");
                BtnDone.Visibility = Visibility.Visible;
                BtnDone.IsEnabled = true;
                BtnFooterCancel.Visibility = Visibility.Collapsed;
            }
            finally
            {
                _isImporting = false;
                BtnAnalyzeNext.IsEnabled = true;
                BtnFooterCancel.IsEnabled = true;
            }
            return;
        }

        if (_isGrammarMode)
        {
            if (_grammarExportImportService == null)
            {
                TextFormatBadge.Text = _loc.GetString("Grammar_ServiceNotAvailable");
                ShowInfoBar(InfoBarSeverity.Error, _loc.GetString("Grammar_ServiceNotAvailable"));
                return;
            }

            if (_isImporting) return;
            _isImporting = true;
            BtnAnalyzeNext.IsEnabled = false;
            GoToStep(3);
            PanelImportProgress.Visibility = Visibility.Visible;
            PanelImportReport.Visibility = Visibility.Collapsed;
            BtnFooterCancel.Visibility = Visibility.Visible;
            BtnFooterCancel.IsEnabled = true;
            BtnFooterBack.Visibility = Visibility.Collapsed;
            BtnDone.Visibility = Visibility.Collapsed;

            var progress = new Progress<ProgressReport>(report =>
            {
                DispatcherQueue.TryEnqueue(() =>
                {
                    BarImportProgress.Value = report.Percent;
                    TextImportProgressMessage.Text = report.Message;
                });
            });

            _importCts?.Dispose();
            _importCts = new CancellationTokenSource();
            BtnCancelImport.IsEnabled = true;

            try
            {
                var content = ContentToImport;
                var fileHint = FileNameHint;
                var cr = ConflictResolution;
                var token = _importCts.Token;

                var importResult = await Task.Run(async () => await _grammarExportImportService.ImportSmartAsync(
                    content,
                    fileHint,
                    cr,
                    token,
                    progress));

                await DispatcherQueue.EnsureOnUIThreadAsync();

                WasCommitted = true;
                PanelImportProgress.Visibility = Visibility.Collapsed;
                PanelImportReport.Visibility = Visibility.Visible;

                IconReportStatus.Glyph = "\uE73E";
                IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush");
                TextReportTitle.Text = _loc.GetString("SmartImport_CommitSuccess");

                TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), importResult.TotalImported);
                TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), importResult.TotalUpdated);
                TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), importResult.TotalSkipped);
                TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), importResult.Errors.Count);
                BtnFooterBack.Visibility = importResult.Errors.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                TextFooterBack.Text = _loc.GetString("SmartImport_ReportBack");
                BtnDone.Visibility = Visibility.Visible;
                BtnDone.IsEnabled = true;
                BtnFooterCancel.Visibility = Visibility.Collapsed;
            }
            catch (OperationCanceledException)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                PanelImportProgress.Visibility = Visibility.Collapsed;
                PanelImportReport.Visibility = Visibility.Visible;
                IconReportStatus.Glyph = "\uE711";
                IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBrush");
                TextReportTitle.Text = _loc.GetString("SmartImport_CancelledTitle");
                TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), 0);
                TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), 0);
                TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), 0);
                TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), 0);
                BtnFooterBack.Visibility = Visibility.Visible;
                TextFooterBack.Text = _loc.GetString("SmartImport_ReportBack");
                BtnDone.Visibility = Visibility.Visible;
                BtnDone.IsEnabled = true;
                BtnFooterCancel.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                PanelImportProgress.Visibility = Visibility.Collapsed;
                PanelImportReport.Visibility = Visibility.Visible;
                IconReportStatus.Glyph = "\uEA39";
                IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
                var errorMsg = ex.InnerException?.Message ?? ex.Message;
                TextReportTitle.Text = string.Format(_loc.GetString("SmartImport_ErrorTitleFormat"), errorMsg);
                TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), 0);
                TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), 0);
                TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), 0);
                TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), 1);
                ShowInfoBar(InfoBarSeverity.Error, errorMsg, _loc.GetString("Common_Error"));
                BtnFooterBack.Visibility = Visibility.Visible;
                TextFooterBack.Text = _loc.GetString("SmartImport_ReportBack");
                BtnDone.Visibility = Visibility.Visible;
                BtnDone.IsEnabled = true;
                BtnFooterCancel.Visibility = Visibility.Collapsed;
            }
            finally
            {
                _isImporting = false;
                BtnAnalyzeNext.IsEnabled = true;
                BtnFooterCancel.IsEnabled = true;
            }
            return;
        }

        BtnAnalyzeNext.IsEnabled = false;
        try
        {
            var content = ContentToImport;
            var fileHint = FileNameHint;
            if (_manualFormatOverride.HasValue)
            {
                fileHint = _manualFormatOverride.Value switch
                {
                    DataFormat.Json => "forced.json",
                    DataFormat.Csv => "forced.csv",
                    DataFormat.Txt => "forced.txt",
                    _ => fileHint
                };
            }
            _analysisResult = await Task.Run(async () => await _exportImportService.AnalyzeSmartImportAsync(content, fileHint));
            await DispatcherQueue.EnsureOnUIThreadAsync();

            if (_analysisResult == null || _analysisResult.TotalParsed == 0)
            {
                ShowInfoBar(InfoBarSeverity.Warning, _loc.GetString("SmartImport_NoContent"));
                return;
            }

            // Populate Step 2 Metrics
            TextMetricTotal.Text = _analysisResult.TotalParsed.ToString();
            TextMetricValid.Text = _analysisResult.ValidCount.ToString();
            TextMetricDuplicates.Text = _analysisResult.DuplicateCount.ToString();
            TextMetricErrors.Text = _analysisResult.InvalidCount.ToString();

            // Populate Preview List
            var successBg = ThemeResourceHelper.GetThemeBrush("SubtleFillColorSecondaryBrush");
            var successBorder = ThemeResourceHelper.GetThemeBrush("SystemFillColorSuccessBrush");
            var successFg = ThemeResourceHelper.GetThemeBrush("SystemFillColorSuccessBrush");

            var cautionBorder = ThemeResourceHelper.GetThemeBrush("SystemFillColorCautionBrush");
            var cautionFg = ThemeResourceHelper.GetThemeBrush("SystemFillColorCautionBrush");

            var criticalBorder = ThemeResourceHelper.GetThemeBrush("SystemFillColorCriticalBrush");
            var criticalFg = ThemeResourceHelper.GetThemeBrush("SystemFillColorCriticalBrush");

            var accentBorder = ThemeResourceHelper.GetThemeBrush("AccentFillColorDefaultBrush");
            var accentFg = ThemeResourceHelper.GetThemeBrush("AccentTextFillColorPrimaryBrush");
            bool isOverwrite = ConflictResolution == ImportConflictResolution.Overwrite;

            _previewItems.Clear();
            foreach (var item in _analysisResult.PreviewItems)
            {
                string posDisplay;
                if (item.AllPartsOfSpeech != null && item.AllPartsOfSpeech.Count > 0)
                {
                    posDisplay = string.Join(" • ", item.AllPartsOfSpeech.Select(WordDto.GetAbbreviation));
                }
                else
                {
                    posDisplay = WordDto.GetAbbreviation(item.PartOfSpeech);
                }

                string meaningDisplay;
                if (item.RichMeanings != null && item.RichMeanings.Count > 1)
                {
                    meaningDisplay = string.Join("; ", item.RichMeanings.Select(m => $"({WordDto.GetAbbreviation(m.PartOfSpeech)}) {m.DefinitionVi}"));
                }
                else if (!string.IsNullOrWhiteSpace(item.DefinitionVi))
                {
                    meaningDisplay = item.DefinitionVi;
                }
                else
                {
                    meaningDisplay = item.DefinitionEn ?? string.Empty;
                }

                var preview = new SmartImportPreviewItem
                {
                    RowNumber = item.RowIndex,
                    Term = item.Term,
                    PartOfSpeech = posDisplay,
                    Meaning = meaningDisplay,
                    Pronunciation = item.PhoneticUk ?? item.PhoneticUs,
                    ExampleSentence = item.Examples,
                    TopicName = item.Topics,
                    ExamType = item.ExamTags,
                    CefrLevel = item.Level != CefrLevel.None ? item.Level.ToString() : null,
                    IsDuplicate = item.IsDuplicate,
                    IsValid = item.IsValid,
                    ValidationMessage = item.ValidationMessage,
                    IsSelected = item.IsValid && (isOverwrite || !item.IsDuplicate),
                    OriginalDto = item,
                    StatusBackgroundBrush = successBg
                };

                if (!item.IsValid)
                {
                    preview.StatusText = _loc.GetString("SmartImport_StatusInvalid");
                    preview.StatusBorderBrush = criticalBorder;
                    preview.StatusForegroundBrush = criticalFg;
                }
                else if (item.IsDuplicate)
                {
                    if (isOverwrite)
                    {
                        preview.StatusText = _loc.GetString("SmartImport_StatusOverwrite");
                        preview.StatusBorderBrush = accentBorder;
                        preview.StatusForegroundBrush = accentFg;
                    }
                    else
                    {
                        preview.StatusText = _loc.GetString("SmartImport_StatusDuplicate");
                        preview.StatusBorderBrush = cautionBorder;
                        preview.StatusForegroundBrush = cautionFg;
                    }
                }
                else
                {
                    preview.StatusText = _loc.GetString("SmartImport_StatusValid");
                    preview.StatusBorderBrush = successBorder;
                    preview.StatusForegroundBrush = successFg;
                }

                preview.PropertyChanged += (s, args) =>
                {
                    if (args.PropertyName == nameof(SmartImportPreviewItem.IsSelected))
                    {
                        UpdateSelectionCount();
                    }
                };

                _previewItems.Add(preview);
            }

            ItemsPreviewListView.ItemsSource = _currentPagePreviewItems;
            _previewCurrentPage = 1;
            RefreshPreviewPage();
            UpdateSelectionCount();
            GoToStep(2);
        }
        catch (Exception ex)
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            var parseErrorMsg = string.Format(_loc.GetString("Common_ParseError"), ex.Message);
            TextFormatBadge.Text = parseErrorMsg;
            IconFormatBadge.Glyph = "\uEA39";
            IconFormatBadge.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
            ShowInfoBar(InfoBarSeverity.Error, parseErrorMsg);
        }
        finally
        {
            BtnAnalyzeNext.IsEnabled = true;
        }
    }
}
