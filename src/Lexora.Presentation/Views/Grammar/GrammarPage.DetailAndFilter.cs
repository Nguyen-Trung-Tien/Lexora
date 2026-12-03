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
    private async void GrammarSearchBox_SearchQueryChanged(object? sender, string query)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadRulesAsync(), nameof(GrammarSearchBox_SearchQueryChanged));
    }

    private async void GrammarSearchBox_SearchSubmitted(object? sender, string query)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.LoadRulesAsync(), nameof(GrammarSearchBox_SearchSubmitted));
    }

    private async void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            await ViewModel.LoadRulesAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] FilterChanged error: {ex.Message}");
        }
    }

    private async void ResetFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            GrammarSearchBox.SearchText = string.Empty;
            if (CefrFilterCombo != null) CefrFilterCombo.SelectedItem = null;
            if (ExamFilterCombo != null) ExamFilterCombo.SelectedItem = null;
            if (TopicFilterCombo != null) TopicFilterCombo.SelectedItem = null;
            ViewModel.ResetFilters();
            await ViewModel.LoadRulesAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] ResetFilters error: {ex.Message}");
        }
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
            BtnSelectMode.Style = (Style)App.Current.Resources["AccentButtonStyle"];
            IconSelectMode.Glyph = "\uE711";
            TextSelectMode.Text = Loc.GetString("Action_CancelSelection");
            RulesListView.SelectionMode = ListViewSelectionMode.Multiple;
            UpdateDeleteSelectedButtonText();
        }
        else
        {
            BtnSelectMode.Style = (Style)App.Current.Resources["DefaultButtonStyle"];
            IconSelectMode.Glyph = "\uE762";
            TextSelectMode.Text = Loc.GetString("Action_SelectMultiple");
            try
            {
                RulesListView.SelectedItems.Clear();
                RulesListView.SelectionMode = ListViewSelectionMode.Single;
            }
            catch { }
            ViewModel.ClearSelection();
        }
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

    private void UpdateDeleteSelectedButtonText()
    {
        TextDeleteSelected.Text = string.Format(Loc.GetString("Action_DeleteSelected"), ViewModel.SelectedRuleIds.Count);
        BtnDeleteSelectedRules.IsEnabled = ViewModel.SelectedRuleIds.Count > 0;
    }

    private void RulesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ViewModel.IsSelectionMode) return;

        ViewModel.SelectedRuleIds.Clear();
        foreach (var item in RulesListView.SelectedItems)
        {
            if (item is GrammarRuleDto rule)
            {
                ViewModel.SelectedRuleIds.Add(rule.Id);
            }
        }
        UpdateDeleteSelectedButtonText();
    }

    private void SelectAllRules_Click(object sender, RoutedEventArgs e)
    {
        RulesListView.SelectAll();
    }

    private void DeselectAllRules_Click(object sender, RoutedEventArgs e)
    {
        RulesListView.SelectedItems.Clear();
        ViewModel.ClearSelection();
        UpdateDeleteSelectedButtonText();
    }

    private async void DeleteSelectedRules_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedRuleIds.Count == 0) return;

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var count = ViewModel.SelectedRuleIds.Count;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Grammar_ConfirmBulkDeleteTitle"),
                Content = string.Format(Loc.GetString("Grammar_ConfirmBulkDeleteMsg"), count),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();

                // 1. Snapshot the IDs to delete BEFORE resetting selection mode or modifying UI!
                var idsToDelete = ViewModel.SelectedRuleIds.ToList();
                if (idsToDelete.Count == 0) return;

                // 2. Disable buttons and exit selection mode cleanly on UI thread
                BtnDeleteSelectedRules.IsEnabled = false;
                BtnSelectMode.IsEnabled = false;

                // Turn off IsSelectionMode first so RulesListView_SelectionChanged will not clear SelectedRuleIds or fire side effects
                ViewModel.IsSelectionMode = false;
                try
                {
                    RulesListView.SelectionMode = ListViewSelectionMode.Single;
                    RulesListView.SelectedItems.Clear();
                }
                catch { }

                int deletedCount = 0;
                Exception? deleteError = null;
                try
                {
                    deletedCount = await ViewModel.DeleteSelectedRulesAsync(idsToDelete);
                }
                catch (Exception ex)
                {
                    deleteError = ex;
                }

                // 3. Re-enable selection button & refresh UI on UI thread
                await DispatcherQueue.EnsureOnUIThreadAsync();
                BtnSelectMode.IsEnabled = true;
                UpdateSelectionModeUI();

                if (deleteError != null)
                {
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), deleteError.Message);
                }
                else
                {
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Grammar_BulkDeleteSuccess"), deletedCount));
                }
            }
        }, nameof(DeleteSelectedRules_Click));
    }
    private async void CopyStructureButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedRule == null || string.IsNullOrWhiteSpace(ViewModel.SelectedRule.Structure)) return;

        try
        {
            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(ViewModel.SelectedRule.Structure);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);

            // Visual feedback: checkmark + "Đã sao chép!"
            IconCopyStructure.Glyph = "\uE73E";
            if (App.Current.Resources.TryGetValue("SystemFillColorSuccessBrush", out var successBrush) && successBrush is Microsoft.UI.Xaml.Media.Brush bSuccess)
            {
                IconCopyStructure.Foreground = bSuccess;
                TextCopyStructure.Foreground = bSuccess;
            }
            TextCopyStructure.Text = Loc.GetString("Action_Copied");

            await Task.Delay(1800);

            IconCopyStructure.Glyph = "\uE8C8";
            IconCopyStructure.ClearValue(FontIcon.ForegroundProperty);
            TextCopyStructure.Text = Loc.GetString("Action_Copy");
            TextCopyStructure.ClearValue(TextBlock.ForegroundProperty);
        }
        catch
        {
            // Clipboard fallback
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Export Handlers
    // ─────────────────────────────────────────────────────────────────────────
    private async void GrammarPageSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (GrammarPageSizeCombo.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Content?.ToString(), out int size))
            {
                await ViewModel.ChangePageSizeAsync(size);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] GrammarPageSizeCombo_SelectionChanged error: {ex.Message}");
        }
    }

    private async void ClosestSuggestion_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Content is string suggestion)
        {
            await ViewModel.ApplyClosestSuggestionAsync(suggestion);
        }
    }

    private async void GrammarSuggestionsListView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is GrammarSuggestionItemDto suggestion)
        {
            await ViewModel.SelectSuggestedRuleAsync(suggestion);
        }
    }

    private async void PlayExampleAudio_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is Button { Tag: string text } && !string.IsNullOrWhiteSpace(text))
            {
                var audioPlayer = App.Current.Services.GetService<IAudioPlayerService>();
                if (audioPlayer != null)
                {
                    await audioPlayer.PlayPronunciationAsync(text);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] PlayExampleAudio_Click error: {ex.Message}");
        }
    }
}
