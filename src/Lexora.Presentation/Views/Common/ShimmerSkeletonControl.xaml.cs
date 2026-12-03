using Lexora.Presentation.Helpers;
using Lexora.Presentation.Services;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;

namespace Lexora.Presentation.Views.Common;

/// <summary>
/// GPU-composited Fluent 2 skeleton loading placeholder that respects Windows Reduced Motion
/// and automatically pauses when unloaded or collapsed.
/// </summary>
public sealed partial class ShimmerSkeletonControl : UserControl
{
    public static readonly DependencyProperty RowCountProperty =
        DependencyProperty.Register(nameof(RowCount), typeof(int), typeof(ShimmerSkeletonControl),
            new PropertyMetadata(4, OnLayoutPropertyChanged));

    public static readonly DependencyProperty CardHeightProperty =
        DependencyProperty.Register(nameof(CardHeight), typeof(double), typeof(ShimmerSkeletonControl),
            new PropertyMetadata(64.0, OnLayoutPropertyChanged));

    public int RowCount
    {
        get => (int)GetValue(RowCountProperty);
        set => SetValue(RowCountProperty, value);
    }

    public double CardHeight
    {
        get => (double)GetValue(CardHeightProperty);
        set => SetValue(CardHeightProperty, value);
    }

    private long _visibilityCallbackToken;

    public ShimmerSkeletonControl()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            if (_visibilityCallbackToken == 0)
            {
                _visibilityCallbackToken = RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => UpdatePulseAnimationState());
            }
            BuildSkeletonRows();
            UpdatePulseAnimationState();
        };

        Unloaded += (_, _) =>
        {
            StopPulseAnimations();
            if (_visibilityCallbackToken != 0)
            {
                UnregisterPropertyChangedCallback(VisibilityProperty, _visibilityCallbackToken);
                _visibilityCallbackToken = 0;
            }
        };
        ActualThemeChanged += (_, _) =>
        {
            BuildSkeletonRows();
            UpdatePulseAnimationState();
        };
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ShimmerSkeletonControl ctrl)
        {
            ctrl.BuildSkeletonRows();
            ctrl.UpdatePulseAnimationState();
        }
    }

    private void BuildSkeletonRows()
    {
        if (SkeletonHost == null) return;

        SkeletonHost.Children.Clear();
        var cardBg = ThemeResourceHelper.GetThemeBrush(this, "CardBackgroundFillColorDefaultBrush");
        var cardBorder = ThemeResourceHelper.GetThemeBrush(this, "CardStrokeColorDefaultBrush");
        var shimmerBar = ThemeResourceHelper.GetThemeBrush(this, "SubtleFillColorSecondaryBrush");

        int safeRows = Math.Clamp(RowCount, 1, 10);
        double safeHeight = Math.Max(40, CardHeight);

        for (int i = 0; i < safeRows; i++)
        {
            var card = new Border
            {
                Height = safeHeight,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 12, 14, 12),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            if (cardBg != null) card.Background = cardBg;
            if (cardBorder != null) card.BorderBrush = cardBorder;

            var inner = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
                },
                ColumnSpacing = 12
            };

            var avatar = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                VerticalAlignment = VerticalAlignment.Center
            };
            if (shimmerBar != null) avatar.Background = shimmerBar;
            Grid.SetColumn(avatar, 0);

            var linesStack = new StackPanel
            {
                Spacing = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            var primaryBar = new Border
            {
                Height = 12,
                Width = i % 2 == 0 ? 180 : 140,
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(4)
            };
            var secondaryBar = new Border
            {
                Height = 10,
                Width = i % 2 == 0 ? 260 : 210,
                HorizontalAlignment = HorizontalAlignment.Left,
                CornerRadius = new CornerRadius(4),
                Opacity = 0.75
            };
            if (shimmerBar != null)
            {
                primaryBar.Background = shimmerBar;
                secondaryBar.Background = shimmerBar;
            }
            linesStack.Children.Add(primaryBar);
            linesStack.Children.Add(secondaryBar);
            Grid.SetColumn(linesStack, 1);

            inner.Children.Add(avatar);
            inner.Children.Add(linesStack);
            card.Child = inner;

            SkeletonHost.Children.Add(card);
        }
    }

    private void UpdatePulseAnimationState()
    {
        if (SkeletonHost == null) return;

        if (Visibility != Visibility.Visible || !AnimationHelper.IsAnimationsEnabled)
        {
            StopPulseAnimations();
            return;
        }

        int index = 0;
        foreach (var child in SkeletonHost.Children)
        {
            if (child is Border border)
            {
                var visual = ElementCompositionPreview.GetElementVisual(border);
                var compositor = visual.Compositor;
                var anim = compositor.CreateScalarKeyFrameAnimation();
                anim.InsertKeyFrame(0f, 0.45f);
                anim.InsertKeyFrame(0.5f, 0.95f);
                anim.InsertKeyFrame(1f, 0.45f);
                anim.Duration = TimeSpan.FromMilliseconds(1300);
                anim.DelayTime = TimeSpan.FromMilliseconds(index * 90);
                anim.IterationBehavior = AnimationIterationBehavior.Forever;
                visual.StartAnimation(nameof(visual.Opacity), anim);
                index++;
            }
        }
    }

    private void StopPulseAnimations()
    {
        if (SkeletonHost == null) return;
        foreach (var child in SkeletonHost.Children)
        {
            if (child is Border border)
            {
                var visual = ElementCompositionPreview.GetElementVisual(border);
                visual.StopAnimation(nameof(visual.Opacity));
                visual.Opacity = 1f;
            }
        }
    }
}
