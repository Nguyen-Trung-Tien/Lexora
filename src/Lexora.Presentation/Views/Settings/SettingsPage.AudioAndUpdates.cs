using Lexora.Application.DTOs;
using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Storage.Pickers;

namespace Lexora.Presentation.Views.Settings;

public sealed partial class SettingsPage
{
    private async void AccentUkButton_Click(object sender, RoutedEventArgs e)
    {
        await SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.SetPreferredAccentAsync("uk");
            DispatcherQueue.TryEnqueue(UpdateAccentButtons);
        }, nameof(AccentUkButton_Click));
    }

    private async void AccentUsButton_Click(object sender, RoutedEventArgs e)
    {
        await SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.SetPreferredAccentAsync("us");
            DispatcherQueue.TryEnqueue(UpdateAccentButtons);
        }, nameof(AccentUsButton_Click));
    }

    private void UpdateAlgorithmButtons()
    {
        bool isFsrs = string.Equals(ViewModel.SpacedRepetitionAlgorithm, "FSRS", StringComparison.OrdinalIgnoreCase);
        var activeBorder = GetThemeBrush("AccentFillColorDefaultBrush");
        var inactiveBorder = GetThemeBrush("CardStrokeColorDefaultBrush");
        var subtleBg = GetThemeBrush("SubtleFillColorSecondaryBrush");
        var cardBg = GetThemeBrush("CardBackgroundFillColorDefaultBrush");

        void ApplyAlgoBtn(Button btn, Border check, bool isActive)
        {
            btn.Style = null;
            if (isActive)
            {
                if (cardBg != null) btn.Background = cardBg;
                if (activeBorder != null) btn.BorderBrush = activeBorder;
                btn.BorderThickness = new Thickness(2);
                check.Visibility = Visibility.Visible;
            }
            else
            {
                if (subtleBg != null) btn.Background = subtleBg;
                if (inactiveBorder != null) btn.BorderBrush = inactiveBorder;
                btn.BorderThickness = new Thickness(1);
                check.Visibility = Visibility.Collapsed;
            }
        }

        ApplyAlgoBtn(AlgorithmSm2Button, AlgorithmSm2Check, !isFsrs);
        ApplyAlgoBtn(AlgorithmFsrsButton, AlgorithmFsrsCheck, isFsrs);
    }

    private async void AlgorithmSm2Button_Click(object sender, RoutedEventArgs e)
    {
        await SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.SetAlgorithmAsync("SM2");
            DispatcherQueue.TryEnqueue(UpdateAlgorithmButtons);
        }, nameof(AlgorithmSm2Button_Click));
    }

    private async void AlgorithmFsrsButton_Click(object sender, RoutedEventArgs e)
    {
        await SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.SetAlgorithmAsync("FSRS");
            DispatcherQueue.TryEnqueue(UpdateAlgorithmButtons);
        }, nameof(AlgorithmFsrsButton_Click));
    }

    private async void TargetRetentionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TargetRetentionCombo.SelectedItem is ComboBoxItem item && item.Tag is string tagStr && double.TryParse(tagStr, System.Globalization.CultureInfo.InvariantCulture, out double val))
        {
            if (Math.Abs(ViewModel.TargetRetention - val) > 0.001)
            {
                await SafeEventHelper.ExecuteSafeAsync(() => ViewModel.SetTargetRetentionAsync(val), nameof(TargetRetentionCombo_SelectionChanged));
            }
        }
    }

    private async void TestVoiceUk_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.TestVoiceAsync("uk");
    }

    private async void TestVoiceUs_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.TestVoiceAsync("us");
    }

    private async void OpenSpeechSettings_Click(object sender, RoutedEventArgs e)
    {
        await ViewModel.OpenWindowsSpeechSettingsAsync();
    }

    private async void CopyDbPath_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(ViewModel.DatabasePath);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);

            // Visual feedback: checkmark + success color — must be on UI thread
            DispatcherQueue.TryEnqueue(() =>
            {
                IconCopyDbPath.Glyph = "\uE73E";
                var bSuccess = GetThemeBrush("SystemFillColorSuccessBrush");
                if (bSuccess != null)
                {
                    IconCopyDbPath.Foreground = bSuccess;
                    TextCopyDbPath.Foreground = bSuccess;
                }
                TextCopyDbPath.Text = Loc.GetString("Action_Copied");
            });

            await Task.Delay(1800);

            // Restore — also must be on UI thread
            DispatcherQueue.TryEnqueue(() =>
            {
                IconCopyDbPath.Glyph = "\uE8C8";
                IconCopyDbPath.ClearValue(FontIcon.ForegroundProperty);
                TextCopyDbPath.Text = Loc.GetString("Action_Copy");
                TextCopyDbPath.ClearValue(TextBlock.ForegroundProperty);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] CopyDbPath error: {ex.Message}");
        }
    }

    private async void SpeechRateCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (SpeechRateCombo?.SelectedItem is ComboBoxItem item &&
                item.Tag is string tagStr &&
                double.TryParse(tagStr, System.Globalization.CultureInfo.InvariantCulture, out var rate))
            {
                await ViewModel.SetSpeechRateAsync(rate);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] SpeechRate error: {ex.Message}");
        }
    }

    private async void TypingPracticeToggle_Toggled(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is ToggleSwitch ts)
            {
                await ViewModel.SetTypingPracticeAsync(ts.IsOn);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] TypingPracticeToggle error: {ex.Message}");
        }
    }
    private async void TestUkVoice_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.TestVoiceAsync("uk");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] TestUkVoice error: {ex.Message}");
        }
    }

    private async void TestUsVoice_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.TestVoiceAsync("us");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] TestUsVoice error: {ex.Message}");
        }
    }
    private void UpdateInlineReleaseNotes()
    {
        if (InlineReleaseNotesPanel == null) return;
        var notes = ViewModel.AvailableUpdate?.ReleaseNotes;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Helpers.ReleaseNotesRenderer.RenderMarkdown(notes, InlineReleaseNotesPanel, this, Loc);
        }
    }

    private async void OpenReleaseNotesLog_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await ShowReleaseNotesLogDialogAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] OpenReleaseNotesLog_Click error: {ex.Message}");
        }
    }

    private async Task ShowReleaseNotesLogDialogAsync(string? version = null)
    {
        var xamlRoot = this.XamlRoot ?? App.Current?.MainWindow?.Content?.XamlRoot;
        if (xamlRoot == null) return;

        var notes = await ViewModel.ReleaseNotesService.GetAllReleaseNotesAsync();
        var dialog = new ReleaseNotesLogDialog(notes, Loc, version);
        await dialog.ShowAsyncSafe(xamlRoot);
    }

    private async void OpenUpdateDetailsPopup_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ViewModel.AvailableUpdate is { } update)
            {
                await ShowUpdateDetailsDialogAsync(update);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SettingsPage] OpenUpdateDetailsPopup_Click error: {ex.Message}");
        }
    }

    private async Task ShowUpdateDetailsDialogAsync(UpdateInfo? updateInfo)
    {
        if (updateInfo == null) return;
        if (this.XamlRoot == null && App.Current?.MainWindow?.Content?.XamlRoot == null) return;

        var dialog = new UpdateDetailsDialog(
            updateInfo,
            Loc,
            onDownloadRequested: () =>
            {
                if (ViewModel.DownloadUpdateCommand.CanExecute(null))
                {
                    ViewModel.DownloadUpdateCommand.Execute(null);
                }
            },
            onInstallRequested: () =>
            {
                if (ViewModel.InstallUpdateCommand.CanExecute(null))
                {
                    ViewModel.InstallUpdateCommand.Execute(null);
                }
            },
            isReadyToInstall: ViewModel.UpdateReadyToInstall);

        await dialog.ShowAsyncSafe(App.Current?.MainWindow?.Content?.XamlRoot ?? this.XamlRoot);
    }
}
