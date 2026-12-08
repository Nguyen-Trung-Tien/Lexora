using Lexora.Application.DTOs.Common;
using Lexora.Presentation.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Controls.Shared;

public sealed partial class ProgressBanner : UserControl
{
    public static readonly DependencyProperty TaskProgressProperty =
        DependencyProperty.Register(nameof(TaskProgress), typeof(BackgroundTaskProgress), typeof(ProgressBanner), new PropertyMetadata(null, OnProgressChanged));

    public event EventHandler? CancelRequested;

    public BackgroundTaskProgress? TaskProgress
    {
        get => (BackgroundTaskProgress?)GetValue(TaskProgressProperty);
        set => SetValue(TaskProgressProperty, value);
    }

    public ProgressBanner()
    {
        InitializeComponent();
        UpdateVisuals();
    }

    private static void OnProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBanner banner) banner.UpdateVisuals();
    }

    public void UpdateProgress(BackgroundTaskProgress? progress)
    {
        TaskProgress = progress;
    }

    private void UpdateVisuals()
    {
        if (BannerRoot == null) return;

        var loc = App.Current?.Services?.GetService<ILocalizationService>();
        CancelButtonText.Text = loc?.GetString("Shared_Cancel") ?? "Cancel";

        if (TaskProgress == null)
        {
            BannerRoot.Visibility = Visibility.Collapsed;
            TaskProgressRing.IsActive = false;
            return;
        }

        BannerRoot.Visibility = Visibility.Visible;
        var p = TaskProgress;
        bool isRunning = p.State == BackgroundTaskState.Running;

        TaskProgressRing.IsActive = isRunning;
        TaskProgressRing.Visibility = isRunning ? Visibility.Visible : Visibility.Collapsed;
        CancelButton.Visibility = isRunning ? Visibility.Visible : Visibility.Collapsed;
        DismissButton.Visibility = isRunning ? Visibility.Collapsed : Visibility.Visible;

        var statusLabel = p.State switch
        {
            BackgroundTaskState.Running => p.StatusKey != null ? (loc?.GetString(p.StatusKey) ?? p.TaskName) : p.TaskName,
            BackgroundTaskState.Completed => $"{p.TaskName} — {loc?.GetString("Progress_Completed") ?? "Completed"}",
            BackgroundTaskState.Cancelled => $"{p.TaskName} — {loc?.GetString("Progress_Cancelled") ?? "Cancelled"}",
            BackgroundTaskState.Failed => $"{p.TaskName} — {loc?.GetString("Progress_Failed") ?? "Failed"}",
            _ => p.TaskName
        };

        TaskTitleText.Text = statusLabel;
        TaskProgressBar.IsIndeterminate = isRunning && p.Percentage <= 0;
        TaskProgressBar.Value = Math.Clamp(p.Percentage, 0, 100);
        PercentageText.Text = p.Percentage > 0 ? $"{p.Percentage:0}%" : string.Empty;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        CancelRequested?.Invoke(this, EventArgs.Empty);
    }

    private void DismissButton_Click(object sender, RoutedEventArgs e)
    {
        TaskProgress = null;
    }
}
