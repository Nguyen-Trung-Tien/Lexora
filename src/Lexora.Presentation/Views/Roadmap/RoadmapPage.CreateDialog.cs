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
    private async void OpenCreateRoadmapDialog_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var targetCombo = new ComboBox
        {
            ItemsSource = ViewModel.ExamTargets,
            SelectedItem = ViewModel.SelectedExamTarget,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var startScoreBox = new NumberBox
        {
            Value = ViewModel.StartingScore,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            SmallChange = 10,
            Minimum = 0
        };

        var targetScoreBox = new NumberBox
        {
            Value = ViewModel.TargetScore,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            SmallChange = 10,
            Minimum = 0
        };

        var durationBox = new NumberBox
        {
            Value = ViewModel.DurationWeeks,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            SmallChange = 1,
            Minimum = 2,
            Maximum = 52
        };

        // Score Presets Container
        var presetsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Margin = new Thickness(0, 4, 0, 0)
        };

        void PopulatePresets(ExamTarget target)
        {
            presetsPanel.Children.Clear();
            if (target == ExamTarget.Toeic)
            {
                startScoreBox.SmallChange = 10;
                startScoreBox.Maximum = 990;
                targetScoreBox.SmallChange = 10;
                targetScoreBox.Maximum = 990;

                double[] toeicScores = [550, 650, 750, 850, 900];
                foreach (var sc in toeicScores)
                {
                    var btn = new Button
                    {
                        Content = $"{sc:F0}",
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(10, 4, 10, 4),
                        Style = (Style)App.Current.Resources["DefaultButtonStyle"]
                    };
                    btn.Click += (s, args) =>
                    {
                        targetScoreBox.Value = sc;
                        startScoreBox.Value = Math.Max(0, sc - 300);
                    };
                    presetsPanel.Children.Add(btn);
                }
            }
            else if (target == ExamTarget.Ielts)
            {
                startScoreBox.SmallChange = 0.5;
                startScoreBox.Maximum = 9.0;
                targetScoreBox.SmallChange = 0.5;
                targetScoreBox.Maximum = 9.0;

                double[] ieltsScores = [5.5, 6.0, 6.5, 7.0, 7.5, 8.0];
                foreach (var sc in ieltsScores)
                {
                    var btn = new Button
                    {
                        Content = $"{sc:F1}",
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(10, 4, 10, 4),
                        Style = (Style)App.Current.Resources["DefaultButtonStyle"]
                    };
                    btn.Click += (s, args) =>
                    {
                        targetScoreBox.Value = sc;
                        startScoreBox.Value = Math.Max(0, sc - 1.5);
                    };
                    presetsPanel.Children.Add(btn);
                }
            }
            else // Vstep
            {
                startScoreBox.SmallChange = 0.5;
                startScoreBox.Maximum = 10.0;
                targetScoreBox.SmallChange = 0.5;
                targetScoreBox.Maximum = 10.0;

                (string label, double sc, double st)[] vstepScores = [("B1 (4.0)", 4.0, 2.0), ("B2 (6.0)", 6.0, 4.0), ("C1 (8.0)", 8.0, 6.0)];
                foreach (var (label, sc, st) in vstepScores)
                {
                    var btn = new Button
                    {
                        Content = label,
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(10, 4, 10, 4),
                        Style = (Style)App.Current.Resources["DefaultButtonStyle"]
                    };
                    btn.Click += (s, args) =>
                    {
                        targetScoreBox.Value = sc;
                        startScoreBox.Value = st;
                    };
                    presetsPanel.Children.Add(btn);
                }
            }
        }

        PopulatePresets((ExamTarget)targetCombo.SelectedItem);
        targetCombo.SelectionChanged += (s, args) =>
        {
            if (targetCombo.SelectedItem is ExamTarget newTarget)
            {
                if (newTarget == ExamTarget.Toeic)
                {
                    startScoreBox.Value = 450;
                    targetScoreBox.Value = 750;
                    durationBox.Value = 12;
                }
                else if (newTarget == ExamTarget.Ielts)
                {
                    startScoreBox.Value = 5.0;
                    targetScoreBox.Value = 6.5;
                    durationBox.Value = 16;
                }
                else
                {
                    startScoreBox.Value = 4.0;
                    targetScoreBox.Value = 6.0;
                    durationBox.Value = 10;
                }
                PopulatePresets(newTarget);
            }
        };

        var contentPanel = new StackPanel
        {
            Spacing = 14,
            MinWidth = 360,
            MaxWidth = 460,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        contentPanel.Children.Add(new TextBlock { Text = ViewModel.Loc.GetString("Roadmap_ExamTarget"), Style = (Style)App.Current.Resources["CaptionTextBlockStyle"] });
        contentPanel.Children.Add(targetCombo);

        contentPanel.Children.Add(new TextBlock { Text = ViewModel.Loc.GetString("Roadmap_QuickStart"), Style = (Style)App.Current.Resources["CaptionTextBlockStyle"] });
        contentPanel.Children.Add(presetsPanel);

        contentPanel.Children.Add(new TextBlock { Text = ViewModel.Loc.GetString("Roadmap_CurrentScore"), Style = (Style)App.Current.Resources["CaptionTextBlockStyle"] });
        contentPanel.Children.Add(startScoreBox);

        contentPanel.Children.Add(new TextBlock { Text = ViewModel.Loc.GetString("Roadmap_TargetScore"), Style = (Style)App.Current.Resources["CaptionTextBlockStyle"] });
        contentPanel.Children.Add(targetScoreBox);

        contentPanel.Children.Add(new TextBlock { Text = ViewModel.Loc.GetString("Roadmap_DurationWeeks"), Style = (Style)App.Current.Resources["CaptionTextBlockStyle"] });
        contentPanel.Children.Add(durationBox);

        var previewBanner = new Border
        {
            Padding = new Thickness(12, 8, 12, 8),
            CornerRadius = new CornerRadius(8),
            Background = GetThemeBrush("SubtleFillColorSecondaryBrush"),
            BorderBrush = GetThemeBrush("CardStrokeColorDefaultBrush"),
            BorderThickness = new Thickness(1)
        };
        var previewText = new TextBlock
        {
            Style = (Style)App.Current.Resources["CaptionTextBlockStyle"],
            Foreground = GetThemeBrush("AccentTextFillColorPrimaryBrush"),
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap
        };
        previewBanner.Child = previewText;
        contentPanel.Children.Add(previewBanner);

        void UpdatePacePreview()
        {
            if (targetCombo.SelectedItem is not ExamTarget t) return;
            double s = double.IsNaN(startScoreBox.Value) ? 0 : startScoreBox.Value;
            double g = double.IsNaN(targetScoreBox.Value) ? 0 : targetScoreBox.Value;
            int w = double.IsNaN(durationBox.Value) ? 12 : Math.Max(2, (int)durationBox.Value);
            var previewEngine = new Lexora.Application.Services.RoadmapEngine();
            var sample = previewEngine.GenerateAdaptiveRoadmap(string.Empty, t, s, g, w);
            int totalItems = sample.Milestones.SelectMany(m => m.Nodes).Sum(n => n.TargetItemCount);
            int daily = Math.Max(1, (int)Math.Ceiling((double)totalItems / (w * 7)));
            previewText.Text = string.Format(
                ViewModel.Loc.GetString("Roadmap_EstimatedPacePreview"),
                daily,
                w,
                sample.Milestones.Count);
        }

        UpdatePacePreview();
        targetCombo.SelectionChanged += (s, args) => UpdatePacePreview();
        startScoreBox.ValueChanged += (s, args) => UpdatePacePreview();
        targetScoreBox.ValueChanged += (s, args) => UpdatePacePreview();
        durationBox.ValueChanged += (s, args) => UpdatePacePreview();

        var dialog = new ContentDialog
        {
            Title = ViewModel.Loc.GetString("Roadmap_CreateGoal"),
            PrimaryButtonText = ViewModel.Loc.GetString("Roadmap_GenerateButton"),
            CloseButtonText = ViewModel.Loc.GetString("Action_Cancel"),
            DefaultButton = ContentDialogButton.Primary,
            CornerRadius = new CornerRadius(16),
            Content = contentPanel,
            XamlRoot = this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot
        };

        var result = await dialog.ShowAsyncSafe(this.XamlRoot ?? App.Current.MainWindow?.Content?.XamlRoot);
        if (result == ContentDialogResult.Primary)
        {
            if (targetCombo.SelectedItem is ExamTarget target)
            {
                ViewModel.SelectedExamTarget = target;
            }
            if (!double.IsNaN(startScoreBox.Value) && startScoreBox.Value >= 0)
            {
                ViewModel.StartingScore = startScoreBox.Value;
            }
            if (!double.IsNaN(targetScoreBox.Value) && targetScoreBox.Value > 0)
            {
                ViewModel.TargetScore = targetScoreBox.Value;
            }
            if (!double.IsNaN(durationBox.Value) && durationBox.Value >= 2)
            {
                ViewModel.DurationWeeks = (int)durationBox.Value;
            }

            await Task.Yield(); // Sequential dialog safety invariant
            await ViewModel.GenerateRoadmapCommand.ExecuteAsync(null);

            DispatcherQueue?.TryEnqueue(() =>
            {
                Bindings.Update();
                UpdateTabButtonsState();
            });
        }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            await Helpers.SafeEventHelper.ExecuteSafeAsync(() => Task.FromException(ex), nameof(OpenCreateRoadmapDialog_Click));
        }
    }
}
