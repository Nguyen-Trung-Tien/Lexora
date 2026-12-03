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
    private async void AddWordButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var soundFeedback = App.Current.Services.GetService<Lexora.Presentation.Services.ISoundFeedbackService>();
            soundFeedback?.PlaySoftTapSound();

            var xamlRoot = (sender as FrameworkElement)?.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new WordEditorDialog(null, ViewModel.AvailableTopics, ViewModel.AvailableExamTags)
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if ((result == ContentDialogResult.Primary || dialog.ResultDto != null) && dialog.ResultDto != null)
            {
                await ViewModel.SaveWordAsync(dialog.ResultDto);
                PopulateTopicFilterCombo();
                Bindings.Update();

                CardSaveSuccessStoryboard.Begin();
                soundFeedback?.PlayCardFlipSound();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), string.Format(Loc.GetString("Vocab_Status_WordAdded"), dialog.ResultDto.Term));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] AddWord error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_AddWord"), ex.Message);
        }
    }

    private async void CopyWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;

        try
        {
            var textToCopy = ViewModel.SelectedWord.Term;
            if (!string.IsNullOrWhiteSpace(ViewModel.SelectedWord.PrimaryDefinition))
            {
                textToCopy += $" - {ViewModel.SelectedWord.PrimaryDefinition}";
            }

            var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
            package.SetText(textToCopy);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);

            // Visual feedback: checkmark + "Đã sao chép!"
            IconCopyWord.Glyph = "\uE73E";
            if (App.Current.Resources.TryGetValue("SystemFillColorSuccessBrush", out var successBrush) && successBrush is Microsoft.UI.Xaml.Media.Brush bSuccess)
            {
                IconCopyWord.Foreground = bSuccess;
                TextCopyWord.Foreground = bSuccess;
            }
            TextCopyWord.Text = Loc.GetString("Action_Copied");

            await Task.Delay(1800);

            IconCopyWord.Glyph = "\uE8C8";
            IconCopyWord.ClearValue(FontIcon.ForegroundProperty);
            TextCopyWord.Text = Loc.GetString("Action_Copy");
            TextCopyWord.ClearValue(TextBlock.ForegroundProperty);
        }
        catch
        {
            // Clipboard fallback
        }
    }

    private async void EditWordButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedWord == null) return;

        try
        {
            // Smooth connected pre-launch card spring
            CardMorphStoryboard.Begin();
            var soundFeedback = App.Current.Services.GetService<Lexora.Presentation.Services.ISoundFeedbackService>();
            soundFeedback?.PlaySoftTapSound();

            var xamlRoot = (sender as FrameworkElement)?.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new WordEditorDialog(ViewModel.SelectedWord, ViewModel.AvailableTopics, ViewModel.AvailableExamTags)
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if ((result == ContentDialogResult.Primary || dialog.ResultDto != null) && dialog.ResultDto != null)
            {
                await ViewModel.SaveWordAsync(dialog.ResultDto);
                PopulateTopicFilterCombo();
                Bindings.Update();

                // Smooth return bounce + pleasant completion feedback
                CardSaveSuccessStoryboard.Begin();
                soundFeedback?.PlayCardFlipSound();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Edit"), string.Format(Loc.GetString("Vocab_Status_WordUpdated"), dialog.ResultDto.Term));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] EditWord error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Edit"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_EditWord"), ex.Message);
        }
    }

    private async void DeleteWordButton_Click(object sender, RoutedEventArgs e)
    {
        var wordToDelete = ViewModel.SelectedWord;
        if (wordToDelete == null) return;
        var wordId = wordToDelete.Id;
        var wordTerm = wordToDelete.Term;

        try
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_DeleteTitle"),
                Content = string.Format(Loc.GetString("Vocab_DeleteConfirm"), wordTerm),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary)
            {
                try
                {
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    await ViewModel.DeleteWordAsync(wordId);
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Vocab_Status_WordDeleted"), wordTerm));
                }
                catch (Exception ex)
                {
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] DeleteWord error: {ex.Message}");
        }
    }
    private async void AddTopicButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var dialog = new TopicEditorDialog
            {
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
            {
                try
                {
                    var created = await ViewModel.CreateTopicAsync(dialog.ResultDto);
                    PopulateTopicFilterCombo();
                    if (created != null)
                    {
                        ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), string.Format(Loc.GetString("Vocab_TopicAdded"), created.Name));
                    }
                }
                catch (Exception ex)
                {
                    ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
                    await ShowErrorDialogAsync(Loc.GetString("Vocab_CreateTopicFailed"), ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] AddTopic error: {ex.Message}");
        }
    }

    private async void AddWordToUnit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is FrameworkElement fe && (fe.Tag as ContextUnitDto ?? fe.DataContext as ContextUnitDto) is ContextUnitDto unit)
            {
                var xamlRoot = fe.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
                var themeService = App.Current.Services.GetService<IThemeService>();
                var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;
                var targetTopicId = unit.Id == Guid.Empty ? (Guid?)null : unit.Id;
                if (targetTopicId.HasValue && !ViewModel.AvailableTopics.Any(t => t.Id == targetTopicId.Value))
                {
                    ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Common_Warning"), Loc.GetString("Vocab_UnitNotFoundOrDeleted"));
                    await ViewModel.LoadContextUnitsAsync();
                    return;
                }

                var dialog = new WordEditorDialog(null, ViewModel.AvailableTopics, ViewModel.AvailableExamTags, preselectedTopicId: targetTopicId)
                {
                    XamlRoot = xamlRoot,
                    RequestedTheme = activeTheme
                };

                var soundFeedback = App.Current.Services.GetService<Lexora.Presentation.Services.ISoundFeedbackService>();
                soundFeedback?.PlaySoftTapSound();

                var result = await dialog.ShowAsyncSafe(xamlRoot);
                if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
                {
                    await ViewModel.SaveWordAsync(dialog.ResultDto);
                    PopulateTopicFilterCombo();
                    Bindings.Update();

                    CardSaveSuccessStoryboard.Begin();
                    soundFeedback?.PlayCardFlipSound();
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), string.Format(Loc.GetString("Vocab_Status_WordAdded"), dialog.ResultDto.Term));
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] AddWordToUnit error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Vocab_AddWord"), ex.Message);
        }
    }

    private async Task ShowErrorDialogAsync(string title, string message)
    {
        try
        {
            var xamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            if (xamlRoot == null) return;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var errTheme = themeService?.CurrentTheme ?? ElementTheme.Default;
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                CloseButtonText = Loc.GetString("Action_Close"),
                XamlRoot = xamlRoot,
                RequestedTheme = errTheme
            };
            await dialog.ShowAsyncSafe(xamlRoot);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] ShowErrorDialog error: {ex.Message}");
        }
    }
    private void TopicMoreButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        var unit = btn.Tag as ContextUnitDto ?? btn.DataContext as ContextUnitDto;
        if (unit == null) return;

        var flyout = new MenuFlyout();

        if (unit.Id == Guid.Empty)
        {
            var itemInfo = new MenuFlyoutItem
            {
                Text = Loc.GetString("Vocab_CannotEditGeneral"),
                IsEnabled = false
            };
            flyout.Items.Add(itemInfo);
        }
        else
        {
            var itemEdit = new MenuFlyoutItem
            {
                Text = Loc.GetString("Vocab_EditTopic"),
                Icon = new FontIcon { Glyph = "\uE70F" }
            };
            itemEdit.Click += async (s, args) => await EditTopicAsync(unit);
            flyout.Items.Add(itemEdit);

            var itemDelete = new MenuFlyoutItem
            {
                Text = Loc.GetString("Vocab_DeleteTopic"),
                Icon = new FontIcon { Glyph = "\uE74D" }
            };
            itemDelete.Click += async (s, args) => await DeleteTopicWithConfirmationAsync(unit);
            flyout.Items.Add(itemDelete);
        }

        flyout.ShowAt(btn);
    }

    private async Task EditTopicAsync(ContextUnitDto unit)
    {
        try
        {
            var existingTopic = ViewModel.AvailableTopics.FirstOrDefault(t => t.Id == unit.Id)
                ?? new TopicDto(unit.Id, unit.Name, unit.Description, null, null);

            var xamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new TopicEditorDialog(existingTopic)
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if (result == ContentDialogResult.Primary && dialog.ResultDto != null)
            {
                await ViewModel.UpdateTopicAsync(unit.Id, dialog.ResultDto);
                PopulateTopicFilterCombo();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Edit"), string.Format(Loc.GetString("Vocab_TopicUpdated"), dialog.ResultDto.Name));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] EditTopic error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Edit"), ex.Message);
        }
    }

    private async Task DeleteTopicWithConfirmationAsync(ContextUnitDto unit)
    {
        try
        {
            var activeTheme = (this.XamlRoot?.Content as FrameworkElement)?.ActualTheme == ElementTheme.Dark ? ElementTheme.Dark : ElementTheme.Light;
            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Vocab_DeleteTopic"),
                Content = string.Format(Loc.GetString("Vocab_DeleteTopicConfirm"), unit.Name),
                PrimaryButtonText = Loc.GetString("Action_Delete"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot,
                RequestedTheme = activeTheme
            };

            var result = await confirmDialog.ShowAsyncSafe();
            if (result == ContentDialogResult.Primary)
            {
                await DispatcherQueue.EnsureOnUIThreadAsync();
                await ViewModel.DeleteTopicAsync(unit.Id);
                await DispatcherQueue.EnsureOnUIThreadAsync();
                PopulateTopicFilterCombo();
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Vocab_TopicDeleted"), unit.Name));
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[VocabularyPage] DeleteTopic error: {ex.Message}");
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Delete"), ex.Message);
        }
    }
}
