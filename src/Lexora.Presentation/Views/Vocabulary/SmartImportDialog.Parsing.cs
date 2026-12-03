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
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".json", ".csv", ".tsv", ".txt", ".tab", ".md"
    };

    private const long MaxFileSizeBytes = 20 * 1024 * 1024; // 20 MB ceiling per AGENTS.md

    private void DropZone_DragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            e.DragUIOverride.Caption = _loc.GetString("SmartImport_DragDropCaption");
            e.DragUIOverride.IsCaptionVisible = true;
            e.DragUIOverride.IsGlyphVisible = true;
            DropZoneBorder.BorderBrush = ThemeResourceHelper.GetThemeBrush("AccentFillColorDefaultBrush") 
                ?? (Brush)App.Current.Resources["AccentFillColorDefaultBrush"];
        }
    }

    private void DropZone_DragLeave(object sender, DragEventArgs e)
    {
        DropZoneBorder.BorderBrush = ThemeResourceHelper.GetThemeBrush("CardStrokeColorDefaultBrush")
            ?? (Brush)App.Current.Resources["CardStrokeColorDefaultBrush"];
    }

    private async void DropZone_Drop(object sender, DragEventArgs e)
    {
        DropZoneBorder.BorderBrush = ThemeResourceHelper.GetThemeBrush("CardStrokeColorDefaultBrush")
            ?? (Brush)App.Current.Resources["CardStrokeColorDefaultBrush"];

        try
        {
            if (e.DataView.Contains(StandardDataFormats.StorageItems))
            {
                var items = await e.DataView.GetStorageItemsAsync();
                await DispatcherQueue.EnsureOnUIThreadAsync();
                if (items.Count > 0 && items[0] is StorageFile file)
                {
                    await LoadSelectedFileAsync(file.Path, file.Name, file);
                }
            }
        }
        catch (Exception ex)
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            TextSelectedFile.Text = string.Format(_loc.GetString("Common_ErrorPrefix"), ex.Message);
            TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
        }
    }

    private async void BtnBrowseFile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var picker = new FileOpenPicker();
            picker.SuggestedStartLocation = PickerLocationId.Desktop;
            picker.FileTypeFilter.Add(".json");
            picker.FileTypeFilter.Add(".csv");
            picker.FileTypeFilter.Add(".txt");
            picker.FileTypeFilter.Add(".tsv");
            picker.FileTypeFilter.Add(".tab");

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
                await LoadSelectedFileAsync(file.Path, file.Name, file);
            }
        }
        catch (Exception ex)
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            TextSelectedFile.Text = string.Format(_loc.GetString("Common_ErrorPrefix"), ex.Message);
            TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
        }
    }

    private async Task LoadSelectedFileAsync(string? filePath, string fileName, StorageFile? storageFile = null)
    {
        await DispatcherQueue.EnsureOnUIThreadAsync();

        try
        {
            var ext = System.IO.Path.GetExtension(fileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            {
                TextSelectedFile.Text = string.Format(
                    _loc.GetString("SmartImport_UnsupportedFileType"),
                    string.IsNullOrEmpty(ext) ? "(no extension)" : ext);
                TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
                ContentToImport = string.Empty;
                FileNameHint = null;
                EvaluateContent();
                BtnAnalyzeNext.IsEnabled = false;
                return;
            }

            // 1. Check file size if path exists
            if (!string.IsNullOrEmpty(filePath) && System.IO.File.Exists(filePath))
            {
                var fileInfo = new System.IO.FileInfo(filePath);
                if (fileInfo.Length > MaxFileSizeBytes)
                {
                    TextSelectedFile.Text = _loc.GetString("SmartImport_FileTooLarge");
                    TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
                    ContentToImport = string.Empty;
                    FileNameHint = null;
                    EvaluateContent();
                    BtnAnalyzeNext.IsEnabled = false;
                    return;
                }
            }

            // 2. Enforce 20MB file size ceiling before in-memory buffering (Rule 04)
            long fileSizeBytes = 0;
            if (!string.IsNullOrEmpty(filePath) && System.IO.File.Exists(filePath))
            {
                fileSizeBytes = new System.IO.FileInfo(filePath).Length;
            }
            else if (storageFile != null)
            {
                var basicProps = await storageFile.GetBasicPropertiesAsync();
                fileSizeBytes = (long)basicProps.Size;
            }

            if (fileSizeBytes > 20 * 1024 * 1024)
            {
                TextSelectedFile.Text = _loc.GetString("SmartImport_FileTooLarge");
                TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
                ContentToImport = string.Empty;
                FileNameHint = null;
                EvaluateContent();
                BtnAnalyzeNext.IsEnabled = false;
                return;
            }

            // Read file content safely
            string content;
            if (!string.IsNullOrEmpty(filePath) && System.IO.File.Exists(filePath))
            {
                try
                {
                    content = await System.IO.File.ReadAllTextAsync(filePath, System.Text.Encoding.UTF8);
                }
                catch
                {
                    using var stream = System.IO.File.OpenRead(filePath);
                    using var reader = new System.IO.StreamReader(stream, detectEncodingFromByteOrderMarks: true);
                    content = await reader.ReadToEndAsync();
                }
            }
            else if (storageFile != null)
            {
                content = await Windows.Storage.FileIO.ReadTextAsync(storageFile);
            }
            else
            {
                throw new System.IO.FileNotFoundException("Could not locate file path.");
            }

            await DispatcherQueue.EnsureOnUIThreadAsync();

            // 3. Check for binary characters (null bytes)
            if (content.Contains('\0'))
            {
                TextSelectedFile.Text = _loc.GetString("SmartImport_BinaryFileError");
                TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
                ContentToImport = string.Empty;
                FileNameHint = null;
                EvaluateContent();
                BtnAnalyzeNext.IsEnabled = false;
                return;
            }

            // 4. Success: bind content
            FileNameHint = fileName;
            ContentToImport = content;
            TextSelectedFile.Text = string.Format(_loc.GetString("SmartImport_SelectedFile"), fileName);
            TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush");
            EvaluateContent();
            BtnAnalyzeNext.IsEnabled = !string.IsNullOrWhiteSpace(ContentToImport) && DetectedFormat != DataFormat.Unknown;
        }
        catch (Exception ex)
        {
            await DispatcherQueue.EnsureOnUIThreadAsync();
            TextSelectedFile.Text = string.Format(_loc.GetString("Common_FileReadError"), ex.Message);
            TextSelectedFile.Foreground = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCriticalBrush");
            ContentToImport = string.Empty;
            FileNameHint = null;
            EvaluateContent();
            BtnAnalyzeNext.IsEnabled = false;
        }
    }

    private async void BtnPasteClipboard_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dataPackage = Clipboard.GetContent();
            if (dataPackage != null && dataPackage.Contains(StandardDataFormats.Text))
            {
                var text = await dataPackage.GetTextAsync();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    InputTextBox.Text = text;
                    ContentToImport = text;
                    UpdatePasteStats();
                    EvaluateContent();
                }
            }
        }
        catch
        {
        }
    }

    private void InputTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (PanelPaste.Visibility == Visibility.Visible)
        {
            ContentToImport = InputTextBox.Text;
            FileNameHint = null;
            UpdatePasteStats();
            EvaluateContent();
        }
    }

    private void UpdatePasteStats()
    {
        var text = InputTextBox.Text ?? string.Empty;
        bool hasText = !string.IsNullOrEmpty(text);
        BtnClearPaste.IsEnabled = hasText;
        if (!hasText)
        {
            TextPasteStats.Text = string.Empty;
            return;
        }

        int lineCount = text.Split('\n').Length;
        int charCount = text.Length;
        TextPasteStats.Text = string.Format(_loc.GetString("SmartImport_LineCount"), lineCount, charCount);
    }

    private void BtnClearPaste_Click(object sender, RoutedEventArgs e)
    {
        InputTextBox.Text = string.Empty;
        ContentToImport = string.Empty;
        UpdatePasteStats();
        EvaluateContent();
    }

    private void EvaluateContent()
    {
        var raw = ContentToImport;
        if (_manualFormatOverride.HasValue)
        {
            DetectedFormat = _manualFormatOverride.Value;
        }
        else
        {
            DetectedFormat = SmartContentDetector.DetectFormat(raw, FileNameHint);
        }
        UpdateDetectionBadge();
        if (BtnAnalyzeNext != null)
        {
            BtnAnalyzeNext.IsEnabled = !string.IsNullOrWhiteSpace(ContentToImport) && DetectedFormat != DataFormat.Unknown;
        }
    }

    private void UpdateDetectionBadge()
    {
        var accentBrush = ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush");
        var successBrush = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorSuccessBrush");
        var cautionBrush = ThemeResourceHelper.GetThemeBrush(this, "SystemFillColorCautionBrush");

        string overrideSuffix = _manualFormatOverride.HasValue ? " (Thủ công)" : "";

        switch (DetectedFormat)
        {
            case DataFormat.Json:
                IconFormatBadge.Glyph = "\uE73E";
                IconFormatBadge.Foreground = successBrush;
                TextFormatBadge.Text = string.Format(_loc.GetString("SmartImport_FormatDetected"), $"JSON{overrideSuffix}");
                break;
            case DataFormat.Csv:
                IconFormatBadge.Glyph = "\uE73E";
                IconFormatBadge.Foreground = successBrush;
                TextFormatBadge.Text = string.Format(_loc.GetString("SmartImport_FormatDetected"), $"CSV{overrideSuffix}");
                break;
            case DataFormat.Txt:
                IconFormatBadge.Glyph = "\uE73E";
                IconFormatBadge.Foreground = accentBrush;
                TextFormatBadge.Text = string.Format(_loc.GetString("SmartImport_FormatDetected"), $"TXT / TSV / Anki{overrideSuffix}");
                break;
            default:
                IconFormatBadge.Glyph = "\uE946";
                IconFormatBadge.Foreground = cautionBrush;
                TextFormatBadge.Text = _loc.GetString("SmartImport_FormatUnknown");
                break;
        }
        UpdateFooterFormatBadge();
    }

    private void MenuFormatAuto_Click(object sender, RoutedEventArgs e)
    {
        _manualFormatOverride = null;
        EvaluateContent();
    }

    private void MenuFormatJson_Click(object sender, RoutedEventArgs e)
    {
        _manualFormatOverride = DataFormat.Json;
        EvaluateContent();
    }

    private void MenuFormatCsv_Click(object sender, RoutedEventArgs e)
    {
        _manualFormatOverride = DataFormat.Csv;
        EvaluateContent();
    }

    private void MenuFormatTxt_Click(object sender, RoutedEventArgs e)
    {
        _manualFormatOverride = DataFormat.Txt;
        EvaluateContent();
    }

    private void MenuItemSampleJson_Click(object sender, RoutedEventArgs e) => LoadSample("json");
    private void MenuItemSampleCsv_Click(object sender, RoutedEventArgs e) => LoadSample("csv");
    private void MenuItemSampleTxt_Click(object sender, RoutedEventArgs e) => LoadSample("txt");

    private void LoadSample(string format)
    {
        if (_sampleProvider != null)
        {
            var sample = _sampleProvider(format);
            UpdateMode(false);
            InputTextBox.Text = sample;
            ContentToImport = sample;
            UpdatePasteStats();
            EvaluateContent();
        }
    }
}
