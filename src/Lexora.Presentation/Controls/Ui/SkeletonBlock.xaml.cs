using Lexora.Presentation.Motion;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Controls.Ui;

public sealed partial class SkeletonBlock : UserControl
{
    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(SkeletonBlock), new PropertyMetadata(true, OnIsActiveChanged));

    public static readonly DependencyProperty BlockCornerRadiusProperty =
        DependencyProperty.Register(nameof(BlockCornerRadius), typeof(CornerRadius), typeof(SkeletonBlock), new PropertyMetadata(new CornerRadius(4)));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public CornerRadius BlockCornerRadius
    {
        get => (CornerRadius)GetValue(BlockCornerRadiusProperty);
        set => SetValue(BlockCornerRadiusProperty, value);
    }

    public SkeletonBlock()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateAnimation();
        SizeChanged += (_, _) => UpdateAnimation();
        Unloaded += (_, _) => CompositionMotion.StopShimmerSweep(ShimmerSweepBar);
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SkeletonBlock block) block.UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        if (ShimmerSweepBar == null) return;

        if (IsActive && MotionTokens.IsAnimationsEnabled)
        {
            ShimmerSweepBar.Visibility = Visibility.Visible;
            CompositionMotion.StartShimmerSweep(ShimmerSweepBar, ActualWidth);
        }
        else
        {
            CompositionMotion.StopShimmerSweep(ShimmerSweepBar);
            ShimmerSweepBar.Visibility = Visibility.Collapsed;
        }
    }
}
