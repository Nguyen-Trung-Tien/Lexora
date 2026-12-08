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
    private async void AddRuleButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var xamlRoot = (sender as FrameworkElement)?.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new GrammarEditorDialog
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };
            dialog.InitializeForCreate();

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if ((result == ContentDialogResult.Primary || dialog.ResultDto != null) && dialog.ResultDto != null)
            {
                await ViewModel.AddRuleAsync(dialog.ResultDto);
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Add"), Loc.GetString("Grammar_Status_RuleAdded"));
            }
        }
        catch (Exception ex)
        {
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Add"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Action_Add"), ex.Message);
        }
    }

    private async void EditRuleButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedRule == null) return;

        try
        {
            var xamlRoot = (sender as FrameworkElement)?.XamlRoot ?? this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot;
            var themeService = App.Current.Services.GetService<IThemeService>();
            var activeTheme = themeService?.CurrentTheme ?? ElementTheme.Default;

            var dialog = new GrammarEditorDialog
            {
                XamlRoot = xamlRoot,
                RequestedTheme = activeTheme
            };
            dialog.InitializeForEdit(ViewModel.SelectedRule);

            var result = await dialog.ShowAsyncSafe(xamlRoot);
            if ((result == ContentDialogResult.Primary || dialog.ResultDto != null) && dialog.ResultDto != null)
            {
                await ViewModel.UpdateRuleAsync(dialog.ResultDto);
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Edit"), Loc.GetString("Grammar_Status_RuleUpdated"));
            }
        }
        catch (Exception ex)
        {
            ShowNotification(InfoBarSeverity.Error, Loc.GetString("Action_Edit"), ex.Message);
            await ShowErrorDialogAsync(Loc.GetString("Action_Edit"), ex.Message);
        }
    }

    private async void MoveToStorageButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.SelectedRule != null)
        {
            var btn = sender as Button;
            if (btn != null) btn.IsEnabled = false;

            try
            {
                var storageService = App.GetScopeProviderFor(ViewModel).GetRequiredService<ILearningStorageService>();
                await storageService.MoveGrammarToStorageAsync(ViewModel.SelectedRule.Id, StorageAdditionReason.Manual);
                
                string toastMsg = string.Format(Loc.GetString("Storage_Toast_Added"), ViewModel.SelectedRule.Title);
                ShowNotification(InfoBarSeverity.Success, Loc.GetString("Nav_LearningStorage"), toastMsg);
                _toastService?.ShowSuccess(toastMsg, Loc.GetString("Nav_LearningStorage"));
            }
            catch (Exception ex)
            {
                ShowNotification(InfoBarSeverity.Warning, Loc.GetString("Nav_LearningStorage"), ex.Message);
                _toastService?.ShowWarning(ex.Message, Loc.GetString("Nav_LearningStorage"));
            }
            finally
            {
                if (btn != null) btn.IsEnabled = true;
            }
        }
    }

    private void GrammarRule_RightTapped(object sender, Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: GrammarRuleDto rule } anchor) return;

        var flyout = new MenuFlyout();
        Helpers.ThemeSyncHelper.SetSyncTheme(flyout, true);
        var editItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Edit"), Tag = rule, Icon = new FontIcon { Glyph = "\uE70F" } };
        editItem.Click += (_, _) =>
        {
            ViewModel.SelectedRule = rule;
            EditRuleButton_Click(this, new RoutedEventArgs());
        };
        var deleteItem = new MenuFlyoutItem { Text = Loc.GetString("Action_Delete"), Tag = rule, Icon = new FontIcon { Glyph = "\uE74D" } };
        deleteItem.Click += (_, _) =>
        {
            ViewModel.SelectedRule = rule;
            DeleteRuleButton_Click(this, new RoutedEventArgs());
        };
        flyout.Items.Add(editItem);
        flyout.Items.Add(new MenuFlyoutSeparator());
        flyout.Items.Add(deleteItem);
        flyout.ShowAt(anchor, e.GetPosition(anchor));
    }

    private async void DeleteRuleButton_Click(object sender, RoutedEventArgs e)
    {
        var ruleToDelete = ViewModel.SelectedRule;
        if (ruleToDelete == null) return;
        var ruleId = ruleToDelete.Id;
        var ruleTitle = ruleToDelete.Title;

        try
        {
            var confirmService = App.Current.Services.GetRequiredService<Controls.Shared.IConfirmDialogService>();
            var xamlRoot = Helpers.DialogHelper.ResolveXamlRoot(this.XamlRoot) ?? this.XamlRoot;
            bool confirmed = await confirmService.ShowConfirmAsync(
                xamlRoot,
                Loc.GetString("Grammar_DeleteTitle"),
                string.Format(Loc.GetString("Grammar_DeleteConfirm"), ruleTitle),
                Loc.GetString("Action_Delete"),
                Loc.GetString("Action_Cancel"),
                isDanger: true);

            if (confirmed)
            {
                try
                {
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    await ViewModel.DeleteRuleAsync(ruleId);
                    await DispatcherQueue.EnsureOnUIThreadAsync();
                    ShowNotification(InfoBarSeverity.Success, Loc.GetString("Action_Delete"), string.Format(Loc.GetString("Grammar_Status_RuleDeleted"), ruleTitle));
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
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] DeleteRule error: {ex.Message}");
        }
    }

    private async void PracticeButton_Click(object sender, RoutedEventArgs e)
    {
        await Helpers.SafeEventHelper.ExecuteSafeAsync(() => ViewModel.StartPracticeAsync(), nameof(PracticeButton_Click));
    }

    private void PracticeOption_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string opt)
        {
            ViewModel.SelectPracticeOption(opt);
        }
    }

    private void NextPracticeQuestion_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.NextPracticeQuestion();
    }

    private void ExitPracticeButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ExitPractice();
    }

    public InfoBarSeverity GetFeedbackSeverity(bool isCorrect)
    {
        return isCorrect ? InfoBarSeverity.Success : InfoBarSeverity.Error;
    }

    public string GetFeedbackTitle(bool isCorrect)
    {
        return isCorrect 
            ? Loc.GetString("Grammar_FeedbackCorrect")
            : Loc.GetString("Grammar_FeedbackIncorrect");
    }

    public Brush GetQuestionReviewBrush(bool? isCorrect)
    {
        string brushKey = isCorrect == true ? "SystemFillColorSuccessBrush" : "SystemFillColorCriticalBrush";
        return Services.ThemeResourceHelper.GetThemeBrush(this, brushKey) ?? new SolidColorBrush(Microsoft.UI.Colors.Transparent);
    }

    public string GetQuestionReviewGlyph(bool? isCorrect)
    {
        return isCorrect == true ? "\uE73E" : "\uE711";
    }

    public string GetQuestionReviewStatusText(bool? isCorrect)
    {
        if (isCorrect == true)
        {
            return Loc.GetString("Grammar_Correct");
        }
        return Loc.GetString("Grammar_Incorrect");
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
            System.Diagnostics.Debug.WriteLine($"[GrammarPage] ShowErrorDialog error: {ex.Message}");
        }
    }
}
