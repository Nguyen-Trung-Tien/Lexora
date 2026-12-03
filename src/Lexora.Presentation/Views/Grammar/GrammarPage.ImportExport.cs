using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.Grammar;

public sealed partial class GrammarPage
{
    private async void ExportJson_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("json", "Grammar JSON File", ".json",
                   progress => ViewModel.ExportToJsonAsync(null, progress));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ExportFailed"), ex.Message);
        }
    }

    private async void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("csv", "Grammar CSV File", ".csv",
                   progress => ViewModel.ExportToCsvAsync(null, progress));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ExportFailed"), ex.Message);
        }
    }

    private async void ExportTxt_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await PerformExportAsync("txt", "Grammar TXT/Markdown File", ".txt",
                   progress => ViewModel.ExportToTxtAsync(null, progress));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ExportFailed"), ex.Message);
        }
    }

    private void ExportImportFlyout_Opening(object sender, object e)
    {
        var count = RulesListView?.SelectedItems?.Count ?? 0;
        if (ExportSelectedMenuItem != null)
        {
            ExportSelectedMenuItem.IsEnabled = count > 0;
            ExportSelectedMenuItem.Text = string.Format(Loc.GetString("Grammar_ExportSelected"), count);
        }
    }

    private async void ExportSelected_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var selectedRules = RulesListView.SelectedItems.OfType<GrammarRuleDto>().ToList();
            if (selectedRules.Count == 0) return;

            var selectedIds = selectedRules.Select(r => r.Id).ToList();
            await PerformExportAsync("csv", "Grammar CSV File", ".csv",
                progress => ViewModel.ExportToCsvAsync(selectedIds, progress));
        }
        catch (Exception ex)
        {
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ExportFailed"), ex.Message);
        }
    }

    private async Task PerformExportAsync(
        string format, string fileTypeDesc, string extension,
        Func<IProgress<ProgressReport>, Task<string>> exportFunc)
    {
        var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark
            ? ElementTheme.Dark : ElementTheme.Light;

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
                DispatcherQueue.TryEnqueue(() =>
                    progressDialog.SetDeterminate(report.Percent, report.Message, report.StepDetail)));

            var content = await exportFunc(progress);
            progressDialog.HideSafe();
            await Task.Yield();

            var defaultName = $"lexora_grammar_{DateTime.Now:yyyyMMdd_HHmmss}";
            await SaveExportFileAsync(content, defaultName, extension, fileTypeDesc);
        }
        catch (Exception ex)
        {
            progressDialog.HideSafe();
            await Task.Yield();
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ExportFailed"), ex.Message);
        }
    }

    private async Task SaveExportFileAsync(
        string content, string defaultName, string extension, string fileTypeDescription)
    {
        string? savedPath = null;
        try
        {
            var savePicker = new FileSavePicker();
            savePicker.SuggestedStartLocation = PickerLocationId.Desktop;
            savePicker.FileTypeChoices.Add(fileTypeDescription, [extension]);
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
            else return; // User cancelled
        }
        catch
        {
            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            savedPath = Path.Combine(desktop, $"{defaultName}{extension}");
            await File.WriteAllTextAsync(savedPath, content);
        }

        if (!string.IsNullOrEmpty(savedPath))
        {
            ShowNotification(InfoBarSeverity.Success, Loc.GetString("Grammar_ExportCompleteTitle"), string.Format(Loc.GetString("Grammar_ExportCompleteMsg"), ViewModel.Rules.Count, Path.GetFileName(savedPath)));

            var exportTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark
                ? ElementTheme.Dark : ElementTheme.Light;
            var dialog = new ContentDialog
            {
                Title = Loc.GetString("Grammar_ExportCompleteTitle"),
                Content = string.Format(Loc.GetString("Grammar_ExportCompleteMsg"),
                    ViewModel.Rules.Count, savedPath),
                PrimaryButtonText = Loc.GetString("Export_OpenFile"),
                SecondaryButtonText = Loc.GetString("Export_OpenFolder"),
                CloseButtonText = Loc.GetString("Action_Close"),
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot,
                RequestedTheme = exportTheme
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

    // ─────────────────────────────────────────────────────────────────────────
    // Import Handlers
    // ─────────────────────────────────────────────────────────────────────────

    private async void SmartImport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Ensure we are on the UI thread before constructing ContentDialog.
            await DispatcherQueue.EnsureOnUIThreadAsync();

            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;

            var dialog = new SmartImportDialog(format => ViewModel.GetSampleTemplate(format), isGrammarMode: true)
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
                    await ViewModel.LoadRulesAsync();
                    await ViewModel.LoadTopicsAsync();
                }
                catch (Exception reloadEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[GrammarPage] Error reloading after import: {reloadEx.Message}");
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
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] SmartImport error: {ex}");
            Services.SafeDialogExtensions.LogSmartImportError("GrammarPage", ex);
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Grammar_ImportFailed"), ex.Message);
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
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ImportFailed"), ex.Message);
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
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ImportFailed"), ex.Message);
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
            await ShowErrorDialogAsync(Loc.GetString("Grammar_ImportFailed"), ex.Message);
        }
    }

    private async Task ShowImportDialogAsync(string format)
    {
        string filterExt = format switch
        {
            "json" => ".json",
            "csv" => ".csv",
            _ => ".txt"
        };
        string? contentToImport = null;
        string? fileName = null;

        try
        {
            var picker = new FileOpenPicker();
            picker.FileTypeFilter.Add(filterExt);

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
                    await ShowErrorDialogAsync(Loc.GetString("Grammar_ImportFailed"), Loc.GetString("SmartImport_FileTooLarge"));
                    return;
                }

                fileName = file.Name;
                contentToImport = await Windows.Storage.FileIO.ReadTextAsync(file);
            }
            else
            {
                return; // User cancelled cleanly
            }
        }
        catch
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(contentToImport))
        {
            var xamlRoot = App.Current.MainWindow?.Content?.XamlRoot ?? this.XamlRoot;
            var dialog = new SmartImportDialog(fmt => ViewModel.GetSampleTemplate(fmt), isGrammarMode: true)
            {
                XamlRoot = xamlRoot
            };
            dialog.LoadInitialContent(contentToImport, fileName ?? "imported_grammar");
            var res = await dialog.ShowAsyncSafe(xamlRoot);
            if (dialog.WasCommitted)
            {
                await Task.Delay(50);
                await DispatcherQueue.EnsureOnUIThreadAsync();

                try
                {
                    await ViewModel.LoadRulesAsync();
                    await ViewModel.LoadTopicsAsync();
                }
                catch (Exception reloadEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[GrammarPage] Error reloading after drag-drop import: {reloadEx.Message}");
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

        var importTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark
            ? ElementTheme.Dark : ElementTheme.Light;

        var progressDialog = new OperationProgressDialog
        {
            Title = Loc.GetString("Progress_ImportingTitle"),
            XamlRoot = this.XamlRoot,
            RequestedTheme = importTheme
        };
        progressDialog.SetDeterminate(0, Loc.GetString("Progress_ReadingFile"), Loc.GetString("Progress_PleaseWait"));
        _ = progressDialog.ShowAsyncSafe();

        var progress = new Progress<ProgressReport>(report =>
            DispatcherQueue.TryEnqueue(() =>
                progressDialog.SetDeterminate(report.Percent, report.Message, report.StepDetail)));

        try
        {
            var importResult = await ViewModel.ImportSmartAsync(contentToImport, fileNameHint, conflictResolution, progress);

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
                InfoBarSeverity.Error => Loc.GetString("Grammar_ImportFailed"),
                InfoBarSeverity.Warning => Loc.GetString("Common_Warning"),
                _ => Loc.GetString("Progress_CompletedTitle")
            };

            ShowNotification(severity, notifTitle, summary);
        }
        catch (Exception ex)
        {
            progressDialog.SetError(
                Loc.GetString("Grammar_ImportFailed"),
                ex.Message,
                Loc.GetString("Action_Close"));

            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Grammar_ImportFailed"), ex.Message);
        }
    }
}
