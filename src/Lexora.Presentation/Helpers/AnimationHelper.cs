using Lexora.Presentation.Motion;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// Attached-property compatibility layer delegating all animations to <see cref="CompositionMotion"/>
/// and <see cref="MotionTokens"/>.
/// </summary>
public static class AnimationHelper
{
    public static bool IsAnimationsEnabled => MotionTokens.IsAnimationsEnabled;

    public static readonly DependencyProperty EnableHoverScaleProperty =
        DependencyProperty.RegisterAttached(
            "EnableHoverScale",
            typeof(bool),
            typeof(AnimationHelper),
            new PropertyMetadata(false, OnEnableHoverScaleChanged));

    public static bool GetEnableHoverScale(DependencyObject obj) => (bool)obj.GetValue(EnableHoverScaleProperty);
    public static void SetEnableHoverScale(DependencyObject obj, bool value) => obj.SetValue(EnableHoverScaleProperty, value);

    public static readonly DependencyProperty EnableEntranceAnimationProperty =
        DependencyProperty.RegisterAttached(
            "EnableEntranceAnimation",
            typeof(bool),
            typeof(AnimationHelper),
            new PropertyMetadata(false, OnEnableEntranceAnimationChanged));

    public static bool GetEnableEntranceAnimation(DependencyObject obj) => (bool)obj.GetValue(EnableEntranceAnimationProperty);
    public static void SetEnableEntranceAnimation(DependencyObject obj, bool value) => obj.SetValue(EnableEntranceAnimationProperty, value);

    private static void OnEnableHoverScaleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not bool enabled) return;

        if (enabled)
        {
            CompositionMotion.AttachInteractiveSpring(element, MotionTokens.HoverScale, MotionTokens.PressScale);
        }
        else
        {
            CompositionMotion.DetachInteractiveSpring(element);
        }
    }

    private static void OnEnableEntranceAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element || e.NewValue is not bool enabled) return;

        element.Loaded -= EntranceElement_Loaded;
        if (enabled)
        {
            element.Loaded += EntranceElement_Loaded;
        }
    }

    private static void EntranceElement_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe)
        {
            fe.Loaded -= EntranceElement_Loaded;
            CompositionMotion.AnimatePageEntrance(fe, MotionTokens.PageSlideOffsetPx, MotionTokens.NormalMs);
        }
    }

    public static void AnimateScaleSpring(FrameworkElement element, float targetScale)
        => CompositionMotion.AnimateScaleSpring(element, targetScale);

    public static void AnimateScale(FrameworkElement element, float targetScale, int durationMs)
        => CompositionMotion.AnimateScale(element, targetScale, durationMs);

    public static void PlayEntranceFadeSlide(FrameworkElement element, float offsetY = 14f, int durationMs = 180, int delayMs = 0)
        => CompositionMotion.AnimatePageEntrance(element, offsetY, durationMs, delayMs);

    public static void PlayStaggeredEntrance(Panel? container, int staggerDelayMs = 35, float offsetY = 14f, int durationMs = 180)
    {
        if (container == null) return;
        var elements = container.Children
            .OfType<FrameworkElement>()
            .Where(fe => fe.Visibility == Visibility.Visible)
            .ToList();
        bool played = false;
        CompositionMotion.AnimateStaggeredEntrance(elements, ref played);
    }

    public static void PrepareConnectedAnimation(string key, UIElement? source)
        => CompositionMotion.PrepareConnectedTransition(key, source);

    public static bool TryStartConnectedAnimation(string key, UIElement? destination)
        => CompositionMotion.TryStartConnectedTransition(key, destination);
}
