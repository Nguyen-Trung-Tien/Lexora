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
}
