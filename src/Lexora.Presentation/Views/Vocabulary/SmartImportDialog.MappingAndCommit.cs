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
    private void RefreshPreviewPage()
    {
        if (_previewCurrentPage > PreviewTotalPages) _previewCurrentPage = PreviewTotalPages;
        if (_previewCurrentPage < 1) _previewCurrentPage = 1;

        _currentPagePreviewItems.Clear();
        var slice = _previewItems.Skip((_previewCurrentPage - 1) * PreviewPageSize).Take(PreviewPageSize);
        foreach (var item in slice)
        {
            _currentPagePreviewItems.Add(item);
        }

        int start = _previewItems.Count > 0 ? (_previewCurrentPage - 1) * PreviewPageSize + 1 : 0;
        int end = Math.Min(_previewCurrentPage * PreviewPageSize, _previewItems.Count);
        TextPreviewPagingInfo.Text = string.Format(
            _loc.GetString("SmartImport_PagingFormat"),
            start, end, _previewItems.Count, _previewCurrentPage, PreviewTotalPages);

        BtnPreviewFirstPage.IsEnabled = _previewCurrentPage > 1;
        BtnPreviewPrevPage.IsEnabled = _previewCurrentPage > 1;
        BtnPreviewNextPage.IsEnabled = _previewCurrentPage < PreviewTotalPages;
        BtnPreviewLastPage.IsEnabled = _previewCurrentPage < PreviewTotalPages;
    }

    private void BtnPreviewFirstPage_Click(object sender, RoutedEventArgs e)
    {
        _previewCurrentPage = 1;
        RefreshPreviewPage();
    }

    private void BtnPreviewPrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_previewCurrentPage > 1)
        {
            _previewCurrentPage--;
            RefreshPreviewPage();
        }
    }

    private void BtnPreviewNextPage_Click(object sender, RoutedEventArgs e)
    {
        if (_previewCurrentPage < PreviewTotalPages)
        {
            _previewCurrentPage++;
            RefreshPreviewPage();
        }
    }

    private void BtnPreviewLastPage_Click(object sender, RoutedEventArgs e)
    {
        _previewCurrentPage = PreviewTotalPages;
        RefreshPreviewPage();
    }

    private void BtnCancelImport_Click(object sender, RoutedEventArgs e)
    {
        _importCts?.Cancel();
        BtnCancelImport.IsEnabled = false;
        TextImportProgressMessage.Text = _loc.GetString("SmartImport_Cancelling");
    }

    private void RadioConflict_Checked(object sender, RoutedEventArgs e)
    {
        UpdateConflictBadges();
    }

    private void UpdateConflictBadges()
    {
        if (_previewItems.Count == 0) return;

        var cautionBorder = ThemeResourceHelper.GetThemeBrush("SystemFillColorCautionBrush");
        var cautionFg = ThemeResourceHelper.GetThemeBrush("SystemFillColorCautionBrush");
        var accentBorder = ThemeResourceHelper.GetThemeBrush("AccentFillColorDefaultBrush");
        var accentFg = ThemeResourceHelper.GetThemeBrush("AccentTextFillColorPrimaryBrush");

        bool isOverwrite = ConflictResolution == ImportConflictResolution.Overwrite;

        foreach (var preview in _previewItems)
        {
            if (preview.IsValid && preview.IsDuplicate)
            {
                if (isOverwrite)
                {
                    preview.StatusText = _loc.GetString("SmartImport_StatusOverwrite");
                    preview.StatusBorderBrush = accentBorder;
                    preview.StatusForegroundBrush = accentFg;
                    preview.IsSelected = true;
                }
                else
                {
                    preview.StatusText = _loc.GetString("SmartImport_StatusDuplicate");
                    preview.StatusBorderBrush = cautionBorder;
                    preview.StatusForegroundBrush = cautionFg;
                    preview.IsSelected = false;
                }
            }
        }
        UpdateSelectionCount();
    }

    private void UpdateSelectionCount()
    {
        int total = _previewItems.Count;
        int selected = _previewItems.Count(x => x.IsSelected);
        TextSelectedCounter.Text = $"{selected} / {total}";
        TextCommitImport.Text = string.Format(_loc.GetString("SmartImport_CommitBtn"), selected);
        BtnCommitImport.IsEnabled = selected > 0;

        if (total == 0 || selected == 0)
        {
            ChkSelectAll.IsChecked = false;
        }
        else if (selected == total)
        {
            ChkSelectAll.IsChecked = true;
        }
        else
        {
            ChkSelectAll.IsChecked = null;
        }
    }

    private void ChkSelectAll_Click(object sender, RoutedEventArgs e)
    {
        bool isChecked = ChkSelectAll.IsChecked == true;
        foreach (var item in _previewItems)
        {
            item.IsSelected = isChecked;
        }
        UpdateSelectionCount();
    }

    private void BtnBackToStep1_Click(object sender, RoutedEventArgs e)
    {
        GoToStep(1);
    }

    private async void BtnCommitImport_Click(object sender, RoutedEventArgs e)
    {
        if (_isImporting) return;

        var selectedItems = _previewItems.Where(x => x.IsSelected).Select(x => x.OriginalDto).ToList();
        if (selectedItems.Count == 0)
        {
            ShowInfoBar(InfoBarSeverity.Warning, _loc.GetString("SmartImport_NoSelectedItems"));
            return;
        }

        _isImporting = true;
        BtnCommitImport.IsEnabled = false;
        BtnFooterBack.IsEnabled = false;
        CommitButtonProgressRing.IsActive = true;
        CommitButtonProgressRing.Visibility = Visibility.Visible;
        IconCommitImport.Visibility = Visibility.Collapsed;
        BtnFooterBack.Visibility = Visibility.Collapsed;
        HideInfoBar();

        GoToStep(3);
        PanelImportProgress.Visibility = Visibility.Visible;
        PanelImportReport.Visibility = Visibility.Collapsed;
        BtnFooterCancel.Visibility = Visibility.Visible;
        BtnFooterCancel.IsEnabled = true;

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
            var request = new SmartImportCommitRequestDto(
                Items: selectedItems,
                ConflictResolution: ConflictResolution
            );

            var token = _importCts.Token;
            CommitResult = await Task.Run(async () => await _exportImportService.CommitSmartImportAsync(request, token, progress));
            await DispatcherQueue.EnsureOnUIThreadAsync();
            WasCommitted = true;

            // Show summary report
            PanelImportProgress.Visibility = Visibility.Collapsed;
            PanelImportReport.Visibility = Visibility.Visible;

            IconReportStatus.Glyph = "\uE73E";
            IconReportStatus.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush");
            TextReportTitle.Text = _loc.GetString("SmartImport_CommitSuccess");

            TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), CommitResult.TotalImported);
            TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), CommitResult.TotalUpdated);
            TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), CommitResult.TotalSkipped);
            TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), CommitResult.TotalErrors);
            BtnFooterBack.Visibility = CommitResult.TotalErrors > 0 ? Visibility.Visible : Visibility.Collapsed;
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
            TextReportAdded.Text = string.Format(_loc.GetString("SmartImport_ImportedCount"), CommitResult?.TotalImported ?? 0);
            TextReportUpdated.Text = string.Format(_loc.GetString("SmartImport_UpdatedCount"), CommitResult?.TotalUpdated ?? 0);
            TextReportSkipped.Text = string.Format(_loc.GetString("SmartImport_SkippedCount"), CommitResult?.TotalSkipped ?? 0);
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
            TextReportErrors.Text = string.Format(_loc.GetString("SmartImport_ErrorCount"), selectedItems.Count);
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
            CommitButtonProgressRing.IsActive = false;
            CommitButtonProgressRing.Visibility = Visibility.Collapsed;
            IconCommitImport.Visibility = Visibility.Visible;
            BtnCommitImport.IsEnabled = true;
            BtnFooterBack.IsEnabled = true;
            BtnFooterCancel.IsEnabled = true;
        }
    }

    private void BtnDeletePreviewItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is SmartImportPreviewItem item)
        {
            _previewItems.Remove(item);
            if (_analysisResult != null)
            {
                int total = _previewItems.Count;
                int valid = _previewItems.Count(x => x.IsValid);
                int duplicates = _previewItems.Count(x => x.IsValid && x.IsDuplicate);
                int errors = _previewItems.Count(x => !x.IsValid);

                TextMetricTotal.Text = total.ToString();
                TextMetricValid.Text = valid.ToString();
                TextMetricDuplicates.Text = duplicates.ToString();
                TextMetricErrors.Text = errors.ToString();
            }

            RefreshPreviewPage();
            UpdateSelectionCount();
        }
    }

    private void BtnDone_Click(object sender, RoutedEventArgs e)
    {
        BtnDone.IsEnabled = false;
        this.HideSafe();
    }
}
