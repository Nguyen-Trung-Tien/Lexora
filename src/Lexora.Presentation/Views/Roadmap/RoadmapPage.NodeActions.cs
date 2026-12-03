using Lexora.Application.DTOs;
using Lexora.Domain.Enums;
using Lexora.Presentation.Services;
using Lexora.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Lexora.Presentation.Views.Roadmap;

public sealed partial class RoadmapPage
{
    private void RenderMilestoneTrack()
    {
        RenderSerpentineCanvas();
    }


    private void NodeCard_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is RoadmapNodeDto node)
        {
            Helpers.AnimationHelper.PrepareConnectedAnimation("nodeTransition", btn);
            ViewModel.SelectNode(node);
            Bindings.Update();
            Helpers.AnimationHelper.TryStartConnectedAnimation("nodeTransition", InspectorTitle);

            RenderMilestoneTrack();
        }
    }


    private void BtnSwitchRoadmap_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            ToolTipService.SetToolTip(btn, Loc.GetString("Roadmap_SelectGoal"));
            if (btn.Content is StackPanel sp && sp.Children.OfType<TextBlock>().FirstOrDefault() is TextBlock tb)
            {
                tb.Text = Loc.GetString("Roadmap_BtnSelect");
            }
        }
    }

    private void BtnResetRoadmap_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            ToolTipService.SetToolTip(btn, Loc.GetString("Roadmap_ResetProgress"));
        }
    }

    private void BtnDeleteRoadmap_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn)
        {
            ToolTipService.SetToolTip(btn, Loc.GetString("Action_Delete"));
        }
    }

    private async void SwitchRoadmapItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is Button btn && btn.Tag is StudyRoadmapDto roadmap)
            {
                await ViewModel.SwitchRoadmapCommand.ExecuteAsync(roadmap.Id);
                UpdateTabButtonsState();
                Bindings.Update();
            }
        }
        catch (Exception ex)
        {
            ViewModel.StatusMessage = ex.Message;
        }
    }

    private async void DeleteCurrentRoadmap_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var targetRoadmap = (sender as FrameworkElement)?.Tag as StudyRoadmapDto ?? ViewModel.ActiveRoadmap;
            if (targetRoadmap == null) return;

            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Roadmap_DeleteConfirmTitle"),
                Content = Loc.GetString("Roadmap_DeleteConfirmMessage"),
                PrimaryButtonText = Loc.GetString("Roadmap_DeleteRoadmap"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                CornerRadius = new CornerRadius(14),
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            var result = await confirmDialog.ShowAsyncSafe(this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot);
            if (result == ContentDialogResult.Primary)
            {
                await Task.Yield();
                await ViewModel.DeleteRoadmapCommand.ExecuteAsync(targetRoadmap.Id);
                UpdateTabButtonsState();
                Bindings.Update();
                RenderMilestoneTrack();
            }
        }
        catch (Exception ex)
        {
            ViewModel.StatusMessage = ex.Message;
        }
    }

    private async void ResetActiveRoadmapProgress_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ViewModel.ActiveRoadmap == null) return;

            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Roadmap_ResetConfirmTitle"),
                Content = Loc.GetString("Roadmap_ResetConfirmMessage"),
                PrimaryButtonText = Loc.GetString("Roadmap_ResetProgress"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                CornerRadius = new CornerRadius(14),
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            var result = await confirmDialog.ShowAsyncSafe(this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot);
            if (result == ContentDialogResult.Primary)
            {
                await Task.Yield();
                await ViewModel.ResetRoadmapProgressCommand.ExecuteAsync(ViewModel.ActiveRoadmap.Id);
                Bindings.Update();
                RenderMilestoneTrack();
            }
        }
        catch (Exception ex)
        {
            ViewModel.StatusMessage = ex.Message;
        }
    }

    private async void ResetRoadmapItem_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var targetRoadmap = (sender as FrameworkElement)?.Tag as StudyRoadmapDto ?? ViewModel.ActiveRoadmap;
            if (targetRoadmap == null) return;

            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Roadmap_ResetConfirmTitle"),
                Content = Loc.GetString("Roadmap_ResetConfirmMessage"),
                PrimaryButtonText = Loc.GetString("Roadmap_ResetProgress"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                CornerRadius = new CornerRadius(14),
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            var result = await confirmDialog.ShowAsyncSafe(this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot);
            if (result == ContentDialogResult.Primary)
            {
                await Task.Yield();
                await ViewModel.ResetRoadmapProgressCommand.ExecuteAsync(targetRoadmap.Id);
                Bindings.Update();
                RenderMilestoneTrack();
            }
        }
        catch (Exception ex)
        {
            ViewModel.StatusMessage = ex.Message;
        }
    }

    private async void ClearInactiveRoadmaps_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var inactivesCount = ViewModel.AllRoadmaps.Count(r => !r.IsActive);
            if (inactivesCount == 0) return;

            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Roadmap_ClearInactiveConfirmTitle"),
                Content = Loc.GetString("Roadmap_ClearInactiveConfirmMessage"),
                PrimaryButtonText = Loc.GetString("Roadmap_ClearInactive"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                CornerRadius = new CornerRadius(14),
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            var result = await confirmDialog.ShowAsyncSafe(this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot);
            if (result == ContentDialogResult.Primary)
            {
                await Task.Yield();
                await ViewModel.ClearInactiveRoadmapsCommand.ExecuteAsync(null);
                Bindings.Update();
            }
        }
        catch (Exception ex)
        {
            ViewModel.StatusMessage = ex.Message;
        }
    }

    private async void ClearAllRoadmaps_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (ViewModel.AllRoadmaps.Count == 0) return;

            var confirmDialog = new ContentDialog
            {
                Title = Loc.GetString("Roadmap_ClearAllConfirmTitle"),
                Content = Loc.GetString("Roadmap_ClearAllConfirmMessage"),
                PrimaryButtonText = Loc.GetString("Roadmap_ClearAll"),
                CloseButtonText = Loc.GetString("Action_Cancel"),
                DefaultButton = ContentDialogButton.Close,
                CornerRadius = new CornerRadius(14),
                XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
            };

            var result = await confirmDialog.ShowAsyncSafe(this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot);
            if (result == ContentDialogResult.Primary)
            {
                await Task.Yield();
                await ViewModel.ClearAllRoadmapsCommand.ExecuteAsync(null);
                Bindings.Update();
                UpdateTabButtonsState();
                RenderMilestoneTrack();
            }
        }
        catch (Exception ex)
        {
            ViewModel.StatusMessage = ex.Message;
        }
    }
}
