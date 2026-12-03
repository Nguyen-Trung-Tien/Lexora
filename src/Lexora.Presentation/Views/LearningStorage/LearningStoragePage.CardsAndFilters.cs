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
    private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.InitializeAsync();
            UpdateSegmentedButtons();
            UpdateSelectionModeUI();
        }, nameof(RefreshBtn_Click));
    }

    private async void TabVocab_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.SwitchTabAsync(0);
            UpdateSegmentedButtons();
            UpdateSelectionModeUI();
        }, nameof(TabVocab_Click));
    }

    private async void TabGrammar_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
        {
            await ViewModel.SwitchTabAsync(1);
            UpdateSegmentedButtons();
            UpdateSelectionModeUI();
        }, nameof(TabGrammar_Click));
    }

    private void PopulateStatusFilterComboBox()
    {
        if (StatusFilterComboBox == null) return;
        var selectedTag = (StatusFilterComboBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "All";
        var filters = new (string Tag, string Key)[]
        {
            ("All", "Storage_FilterAll"),
            ("Weak", "Storage_FilterWeak"),
            ("Learning", "Storage_FilterLearning"),
            ("New", "Storage_FilterNew"),
            ("Mastered", "Storage_FilterMastered"),
            ("DueToday", "Storage_FilterDueToday")
        };

        StatusFilterComboBox.SelectionChanged -= FilterComboBox_SelectionChanged;
        try
        {
            StatusFilterComboBox.Items.Clear();
            int selectedIndex = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                var item = new ComboBoxItem
                {
                    Tag = filters[i].Tag,
                    Content = Loc.GetString(filters[i].Key)
                };
                StatusFilterComboBox.Items.Add(item);
                if (filters[i].Tag == selectedTag) selectedIndex = i;
            }
            StatusFilterComboBox.SelectedIndex = selectedIndex;
        }
        finally
        {
            StatusFilterComboBox.SelectionChanged += FilterComboBox_SelectionChanged;
        }
    }

    private void UpdateSegmentedButtons()
    {
        if (TextVocabTab != null) TextVocabTab.Text = Loc.GetString("Vocab_NavTab");
        if (TextGrammarTab != null) TextGrammarTab.Text = Loc.GetString("Grammar_NavTab");

        var cardBg = ThemeResourceHelper.GetThemeBrush(this, "CardBackgroundFillColorDefaultBrush");
        var cardStroke = ThemeResourceHelper.GetThemeBrush(this, "CardStrokeColorDefaultBrush");
        var accentText = ThemeResourceHelper.GetThemeBrush(this, "AccentTextFillColorPrimaryBrush");
        var secondaryText = ThemeResourceHelper.GetThemeBrush(this, "TextFillColorSecondaryBrush");
        var layerBg = ThemeResourceHelper.GetThemeBrush(this, "LayerFillColorDefaultBrush");
        var subtleBg = ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush");
        var transparent = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);

        void ApplySegment(Button? btn, Border? badge, bool isActive)
        {
            if (btn == null) return;
            if (isActive)
            {
                if (cardBg != null) btn.Background = cardBg;
                if (cardStroke != null) btn.BorderBrush = cardStroke;
                btn.BorderThickness = new Thickness(1);
                if (accentText != null) btn.Foreground = accentText;
                if (badge != null && layerBg != null) badge.Background = layerBg;
            }
            else
            {
                btn.Background = transparent;
                btn.BorderThickness = new Thickness(0);
                if (secondaryText != null) btn.Foreground = secondaryText;
                if (badge != null && subtleBg != null) badge.Background = subtleBg;
            }
        }

        ApplySegment(BtnVocabTab, BadgeVocab, ViewModel.IsVocabTabSelected);
        ApplySegment(BtnGrammarTab, BadgeGrammar, ViewModel.IsGrammarTabSelected);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _searchCts?.Cancel();
        var cts = new CancellationTokenSource();
        _searchCts = cts;
        var token = cts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(250, token);
                if (token.IsCancellationRequested) return;

                DispatcherQueue.TryEnqueue(async () =>
                {
                    if (!token.IsCancellationRequested)
                    {
                        await ViewModel.SearchAsync(StorageSearchBox.Text);
                    }
                });
            }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException) { }
        }, token);
    }

    private async void FilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ViewModel == null) return;
        if (StatusFilterComboBox?.SelectedItem is ComboBoxItem item && item.Tag is string tag)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.ApplyFilterAsync(tag), nameof(FilterComboBox_SelectionChanged));
        }
    }

    private async void PaginationBar_PreviousRequested(object? sender, EventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.PreviousPageAsync(), nameof(PaginationBar_PreviousRequested));
    }

    private async void PaginationBar_NextRequested(object? sender, EventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.NextPageAsync(), nameof(PaginationBar_NextRequested));
    }

    private async void CardAudioBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is LearningStorageItemDto item)
        {
            var term = item.Word?.Term ?? item.Title;
            if (!string.IsNullOrWhiteSpace(term))
            {
                await ViewModel.PlayAudioAsync(term);
            }
        }
    }

    private async void CardMasteredBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is LearningStorageItemDto item)
        {
            try
            {
                await ViewModel.MarkAsMasteredAsync(item);
                _toastService?.ShowSuccess(Loc.GetString("Storage_Toast_Mastered"));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] CardMastered error: {ex.Message}");
                _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
            }
        }
    }

    private void CardMenuFlyout_Opening(object? sender, object e)
    {
        if (sender is MenuFlyout flyout)
        {
            var item = (flyout.Target as FrameworkElement)?.Tag as LearningStorageItemDto;
            if (flyout.Items.Count >= 5)
            {
                if (flyout.Items[0] is MenuFlyoutItem item0) { item0.Text = Loc.GetString("Storage_FilterWeak"); item0.Tag = item; }
                if (flyout.Items[1] is MenuFlyoutItem item1) { item1.Text = Loc.GetString("Storage_FilterLearning"); item1.Tag = item; }
                if (flyout.Items[2] is MenuFlyoutItem item2) { item2.Text = Loc.GetString("Storage_BtnEditNote"); item2.Tag = item; }
                if (flyout.Items[4] is MenuFlyoutItem item4) { item4.Text = Loc.GetString("Storage_BtnRemove"); item4.Tag = item; }
            }
        }
    }

    private ElementTheme GetActiveTheme()
    {
        var themeService = App.Current?.Services?.GetService<IThemeService>();
        if (themeService != null && themeService.CurrentTheme != ElementTheme.Default)
        {
            return themeService.CurrentTheme;
        }

        if ((this.XamlRoot?.Content as FrameworkElement)?.ActualTheme is { } actual && actual != ElementTheme.Default)
        {
            return actual;
        }

        return ElementTheme.Default;
    }

    private async void MenuMarkWeak_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem menuItem && menuItem.Tag is LearningStorageItemDto item)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
            {
                await ViewModel.UpdateStatusAsync((item.Id, StorageLearningStatus.Weak));
                _toastService?.ShowInfo(Loc.GetString("Storage_Toast_StatusUpdated"));
            }, nameof(MenuMarkWeak_Click));
        }
    }

    private async void MenuMarkLearning_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem menuItem && menuItem.Tag is LearningStorageItemDto item)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
            {
                await ViewModel.UpdateStatusAsync((item.Id, StorageLearningStatus.Learning));
                _toastService?.ShowInfo(Loc.GetString("Storage_Toast_StatusUpdated"));
            }, nameof(MenuMarkLearning_Click));
        }
    }

    private async void MenuEditNote_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem menuItem && menuItem.Tag is LearningStorageItemDto item)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
            {
                var noteBox = new TextBox
                {
                    Text = item.Note ?? string.Empty,
                    PlaceholderText = Loc.GetString("Storage_Dialog_AddNotePlaceholder"),
                    AcceptsReturn = true,
                    Height = 100,
                    Margin = new Thickness(0, 10, 0, 0)
                };

                var activeTheme = GetActiveTheme();

                var dialog = new ContentDialog
                {
                    Title = Loc.GetString("Storage_Dialog_EditNoteTitle"),
                    Content = noteBox,
                    PrimaryButtonText = Loc.GetString("Action_Save"),
                    CloseButtonText = Loc.GetString("Action_Cancel"),
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = this.XamlRoot,
                    RequestedTheme = activeTheme
                };

                string? savedNoteText = null;
                dialog.PrimaryButtonClick += (s, args) =>
                {
                    savedNoteText = noteBox.Text;
                };

                var res = await dialog.ShowAsyncSafe(this.XamlRoot);
                await DispatcherQueue.EnsureOnUIThreadAsync();

                if (res == ContentDialogResult.Primary && savedNoteText != null)
                {
                    try
                    {
                        await ViewModel.SaveNoteAsync((item.Id, savedNoteText));
                        _toastService?.ShowSuccess(Loc.GetString("Storage_Toast_StatusUpdated"));
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] SaveNote error: {ex.Message}");
                        _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
                    }
                }
            }, nameof(MenuEditNote_Click));
        }
    }

    private async void MenuRemove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuFlyoutItem menuItem && menuItem.Tag is LearningStorageItemDto item)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(async () =>
            {
                var activeTheme = GetActiveTheme();

                var dialog = new ContentDialog
                {
                    Title = Loc.GetString("Storage_Dialog_ConfirmRemoveTitle"),
                    Content = Loc.GetString("Storage_Dialog_ConfirmRemoveMessage"),
                    PrimaryButtonText = Loc.GetString("Action_Delete"),
                    CloseButtonText = Loc.GetString("Action_Cancel"),
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.XamlRoot,
                    RequestedTheme = activeTheme
                };

                var res = await dialog.ShowAsyncSafe(this.XamlRoot);
                if (res == ContentDialogResult.Primary)
                {
                    try
                    {
                        await ViewModel.RemoveItemAsync(item);
                        _toastService?.ShowSuccess(Loc.GetString("Storage_Toast_Removed"));
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[LearningStoragePage] RemoveItem error: {ex.Message}");
                        _toastService?.ShowError(ex.Message, Loc.GetString("Common_Error"));
                    }
                }
            }, nameof(MenuRemove_Click));
        }
    }
}
