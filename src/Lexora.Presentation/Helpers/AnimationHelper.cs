using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// GPU-composited Fluent 2 micro-interaction animations (spring hover/press scale,
/// staggered entrance fade/slide, and reduced-motion-aware connected animations)
/// using WinUI 3 Composition API.
/// </summary>
public static class AnimationHelper
{
    private static readonly UISettings? SharedUiSettings = CreateUiSettings();

    private static UISettings? CreateUiSettings()
    {
        try { return new UISettings(); }
        catch { return null; }
    }

    public static bool IsAnimationsEnabled
    {
        get
        {
            try
            {
                return SharedUiSettings?.AnimationsEnabled ?? true;
            }
            catch
            {
                return true;
            }
        }
    }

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
        if (d is not UIElement element || e.NewValue is not bool enabled) return;

        element.PointerEntered -= Element_PointerEntered;
        element.PointerExited -= Element_PointerExited;
        element.PointerPressed -= Element_PointerPressed;
        element.PointerReleased -= Element_PointerReleased;
        element.PointerCanceled -= Element_PointerExited;
        element.PointerCaptureLost -= Element_PointerExited;

        if (enabled)
        {
            element.PointerEntered += Element_PointerEntered;
            element.PointerExited += Element_PointerExited;
            element.PointerPressed += Element_PointerPressed;
            element.PointerReleased += Element_PointerReleased;
            element.PointerCanceled += Element_PointerExited;
            element.PointerCaptureLost += Element_PointerExited;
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
            PlayEntranceFadeSlide(fe, 10f, 200);
        }
    }

    private static void Element_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe)
        {
            AnimateScaleSpring(fe, 1.015f);
        }
    }

    private static void Element_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe)
        {
            AnimateScaleSpring(fe, 1.0f);
        }
    }

    private static void Element_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe)
        {
            AnimateScale(fe, 0.985f, 80);
        }
    }

    private static void Element_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement fe)
        {
            AnimateScaleSpring(fe, 1.015f);
        }
    }

    public static void AnimateScaleSpring(FrameworkElement element, float targetScale)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        if (!IsAnimationsEnabled)
        {
            visual.Scale = new Vector3(targetScale, targetScale, 1f);
            return;
        }

        var compositor = visual.Compositor;
        var spring = compositor.CreateSpringVector3Animation();
        spring.FinalValue = new Vector3(targetScale, targetScale, 1f);
        spring.DampingRatio = 0.74f;
        spring.Period = TimeSpan.FromMilliseconds(55);
        visual.StartAnimation(nameof(visual.Scale), spring);
    }

    public static void AnimateScale(FrameworkElement element, float targetScale, int durationMs)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        if (!IsAnimationsEnabled || durationMs <= 0)
        {
            visual.Scale = new Vector3(targetScale, targetScale, 1f);
            return;
        }

        var compositor = visual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.InsertKeyFrame(1f, new Vector3(targetScale, targetScale, 1f), compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1.0f)));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);

        visual.StartAnimation(nameof(visual.Scale), anim);
    }

    public static void PlayEntranceFadeSlide(FrameworkElement element, float offsetY = 12f, int durationMs = 220, int delayMs = 0)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);

        if (!IsAnimationsEnabled || durationMs <= 0)
        {
            visual.Opacity = 1f;
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            return;
        }

        var compositor = visual.Compositor;
        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(0f, offsetY, 0f));

        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1.0f));
        var delay = TimeSpan.FromMilliseconds(Math.Max(0, delayMs));
        var duration = TimeSpan.FromMilliseconds(durationMs);

        var fadeAnim = compositor.CreateScalarKeyFrameAnimation();
        fadeAnim.InsertKeyFrame(0f, 0f);
        fadeAnim.InsertKeyFrame(1f, 1f, easing);
        fadeAnim.Duration = duration;
        fadeAnim.DelayTime = delay;

        var slideAnim = compositor.CreateVector3KeyFrameAnimation();
        slideAnim.InsertKeyFrame(0f, new Vector3(0f, offsetY, 0f));
        slideAnim.InsertKeyFrame(1f, Vector3.Zero, easing);
        slideAnim.Duration = duration;
        slideAnim.DelayTime = delay;

        visual.StartAnimation(nameof(visual.Opacity), fadeAnim);
        visual.StartAnimation("Translation", slideAnim);
    }

    public static void PlayStaggeredEntrance(Panel? container, int staggerDelayMs = 35, float offsetY = 12f, int durationMs = 220)
    {
        if (container == null) return;

        int index = 0;
        foreach (var child in container.Children)
        {
            if (child is FrameworkElement fe && fe.Visibility == Visibility.Visible)
            {
                PlayEntranceFadeSlide(fe, offsetY, durationMs, delayMs: Math.Min(index, 8) * staggerDelayMs);
                index++;
            }
        }
    }

    public static void PrepareConnectedAnimation(string key, UIElement? source)
    {
        if (!IsAnimationsEnabled || source == null || string.IsNullOrWhiteSpace(key)) return;
        try
        {
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate(key, source);
        }
        catch
        {
            // Safe fallback when source is not in visual tree
        }
    }

    public static bool TryStartConnectedAnimation(string key, UIElement? destination)
    {
        if (!IsAnimationsEnabled || destination == null || string.IsNullOrWhiteSpace(key)) return false;
        try
        {
            var anim = ConnectedAnimationService.GetForCurrentView().GetAnimation(key);
            return anim != null && anim.TryStart(destination);
        }
        catch
        {
            return false;
        }
    }
}
