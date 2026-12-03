using System.Collections.ObjectModel;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Views.LearningStorage;

public sealed partial class LearningStoragePage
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
            BtnSelectMode.Style = (Style)App.Current.Resources["AccentButtonStyle"];
            TextSelectMode.Text = Loc.GetString("Action_CancelSelection");
            IconSelectMode.Glyph = "\uE711";
            StorageListView.SelectionMode = ListViewSelectionMode.Multiple;
            UpdateDeleteSelectedButtonText();
        }
        else
        {
            BtnSelectMode.Style = (Style)App.Current.Resources["DefaultButtonStyle"];
            TextSelectMode.Text = Loc.GetString("Action_SelectMultiple");
            IconSelectMode.Glyph = "\uE762";
            try
            {
                StorageListView.SelectedItems.Clear();
                StorageListView.SelectionMode = ListViewSelectionMode.None;
            }
            catch { }
            ViewModel.ClearSelection();
            UpdateDeleteSelectedButtonText();
        }
    }

    private void StorageListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ViewModel.IsSelectionMode)
        {
            try
            {
                StorageListView.SelectedItems.Clear();
            }
            catch { }
            return;
        }

        ViewModel.SelectedItemIds.Clear();
        foreach (var item in StorageListView.SelectedItems)
        {
            if (item is LearningStorageItemDto storageItem)
            {
                ViewModel.SelectedItemIds.Add(storageItem.Id);
            }
        }
        ViewModel.NotifySelectionChanged();
        UpdateDeleteSelectedButtonText();
    }

    private void SelectAllItems_Click(object sender, RoutedEventArgs e)
    {
        StorageListView.SelectAll();
    }

    private void DeselectAllItems_Click(object sender, RoutedEventArgs e)
    {
        StorageListView.SelectedItems.Clear();
    }

    private void UpdateDeleteSelectedButtonText()
    {
        TextDeleteSelected.Text = string.Format(Loc.GetString("Action_DeleteSelected"), ViewModel.SelectedItemIds.Count);
        BtnDeleteSelectedItems.IsEnabled = ViewModel.SelectedItemIds.Count > 0;
    }

    private async void DeleteSelectedItems_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedItemIds.Count == 0) return;
        if (ViewModel.IsLoading || ViewModel.IsOperating)
        {
            _toastService?.ShowWarning(Loc.GetString("Storage_Toast_OperationInProgress"), Loc.GetString("Nav_LearningStorage"));
            return;
        }

        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            var count = ViewModel.SelectedItemIds.Count;
            var activeTheme = GetActiveTheme();
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Storage_ConfirmBulkDeleteTitle"),
                Content = string.Format(Loc.GetString("Storage_ConfirmBulkDeleteMsg"), count),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result != ContentDialogResult.Primary) return;

            await DispatcherQueue.EnsureOnUIThreadAsync();

            // 1. Snapshot the IDs to delete BEFORE resetting selection mode or modifying UI!
            var idsToDelete = ViewModel.SelectedItemIds.ToList();
            if (idsToDelete.Count == 0) return;

            // 2. Disable buttons and exit selection mode cleanly on UI thread FIRST!
            BtnDeleteSelectedItems.IsEnabled = false;
            BtnSelectMode.IsEnabled = false;

            // Turn off IsSelectionMode first so StorageListView_SelectionChanged will not clear SelectedItemIds or corrupt SelectionModel
            ViewModel.IsSelectionMode = false;
            try
            {
                StorageListView.SelectionMode = ListViewSelectionMode.None;
                StorageListView.SelectedItems.Clear();
            }
            catch { }

            // 3. Perform deletion with graceful error handling and without secondary dialog conflicts
            int deletedCount = 0;
            Exception? deleteError = null;

            try
            {
                deletedCount = await ViewModel.DeleteSelectedItemsAsync(idsToDelete);
            }
            catch (Exception ex)
            {
                deleteError = ex;
            }

            // 4. Re-enable selection mode button and refresh UI
            await DispatcherQueue.EnsureOnUIThreadAsync();
            BtnSelectMode.IsEnabled = true;
            UpdateSelectionModeUI();

            // 5. Toast notification
            if (deleteError != null)
            {
                _toastService?.ShowError(deleteError.Message, Loc.GetString("Common_Error"));
            }
            else
            {
                _toastService?.ShowSuccess(string.Format(Loc.GetString("Storage_BulkDeleteSuccessMsg"), deletedCount), Loc.GetString("Action_Delete"));
            }
        }, nameof(DeleteSelectedItems_Click));
    }
}
