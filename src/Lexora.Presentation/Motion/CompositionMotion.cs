using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;

namespace Lexora.Presentation.Motion;

/// <summary>
/// Centralized 60fps WinUI 3 Composition API animation engine covering all 6 Lexora v2.0 motion groups.
/// Automatically respects OS UISettings.AnimationsEnabled and cleans up event handlers on Unloaded.
/// </summary>
public static class CompositionMotion
{
    private static readonly ConditionalWeakTable<UIElement, InteractiveHookState> InteractiveHooks = new();

    private sealed class InteractiveHookState
    {
        public PointerEventHandler? Entered;
        public PointerEventHandler? Exited;
        public PointerEventHandler? Pressed;
        public PointerEventHandler? Released;
        public RoutedEventHandler? Unloaded;
    }

    // -------------------------------------------------------------------------
    // Group 1: 6-Hub Page Transition (180ms, 14px slide + opacity, CubicBezier)
    // -------------------------------------------------------------------------
    public static void AnimatePageEntrance(FrameworkElement? element, float offsetY = MotionTokens.PageSlideOffsetPx, int durationMs = MotionTokens.NormalMs, int delayMs = 0)
    {
        if (element == null) return;

        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);

        if (!MotionTokens.IsAnimationsEnabled || durationMs <= 0)
        {
            visual.Opacity = 1f;
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            return;
        }

        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2);
        var duration = TimeSpan.FromMilliseconds(durationMs);
        var delay = TimeSpan.FromMilliseconds(Math.Max(0, delayMs));

        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(0f, offsetY, 0f));

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, easing);
        fade.Duration = duration;
        fade.DelayTime = delay;

        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0f, new Vector3(0f, offsetY, 0f));
        slide.InsertKeyFrame(1f, Vector3.Zero, easing);
        slide.Duration = duration;
        slide.DelayTime = delay;

        visual.StartAnimation(nameof(visual.Opacity), fade);
        visual.StartAnimation("Translation", slide);
    }

    public static void SchedulePostLayoutEntrance(FrameworkElement? element, float offsetY = MotionTokens.PageSlideOffsetPx, int durationMs = MotionTokens.NormalMs)
    {
        if (element == null) return;

        if (!MotionTokens.IsAnimationsEnabled || durationMs <= 0)
        {
            AnimatePageEntrance(element, offsetY, durationMs: 0);
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(0f, offsetY, 0f));

        if (element.IsLoaded)
        {
            var dq = element.DispatcherQueue;
            if (dq != null)
            {
                dq.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    AnimatePageEntrance(element, offsetY, durationMs);
                });
            }
            else
            {
                AnimatePageEntrance(element, offsetY, durationMs);
            }
            return;
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            element.Loaded -= OnLoaded;
            var dq = element.DispatcherQueue;
            if (dq != null)
            {
                dq.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    AnimatePageEntrance(element, offsetY, durationMs);
                });
            }
            else
            {
                AnimatePageEntrance(element, offsetY, durationMs);
            }
        }

        element.Loaded += OnLoaded;
    }

    public static void SchedulePostLayoutTabEntrance(FrameworkElement? element, bool fromRight, int durationMs = MotionTokens.FastMs)
    {
        if (element == null) return;

        if (!MotionTokens.IsAnimationsEnabled || durationMs <= 0)
        {
            AnimateTabEntrance(element, fromRight, durationMs: 0);
            return;
        }

        float offsetX = fromRight ? 16f : -16f;
        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);
        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(offsetX, 0f, 0f));

        if (element.IsLoaded)
        {
            var dq = element.DispatcherQueue;
            if (dq != null)
            {
                dq.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    AnimateTabEntrance(element, fromRight, durationMs);
                });
            }
            else
            {
                AnimateTabEntrance(element, fromRight, durationMs);
            }
            return;
        }

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            element.Loaded -= OnLoaded;
            var dq = element.DispatcherQueue;
            if (dq != null)
            {
                dq.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    AnimateTabEntrance(element, fromRight, durationMs);
                });
            }
            else
            {
                AnimateTabEntrance(element, fromRight, durationMs);
            }
        }

        element.Loaded += OnLoaded;
    }

    // -------------------------------------------------------------------------
    // Group 1b: Unified Workspace Tab Transition (120ms, horizontal 16px slide + opacity)
    // -------------------------------------------------------------------------
    public static void AnimateTabEntrance(FrameworkElement? element, bool fromRight, int durationMs = MotionTokens.FastMs)
    {
        if (element == null) return;

        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);

        if (!MotionTokens.IsAnimationsEnabled || durationMs <= 0)
        {
            visual.Opacity = 1f;
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            return;
        }

        float offsetX = fromRight ? 16f : -16f;
        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2);
        var duration = TimeSpan.FromMilliseconds(durationMs);

        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(offsetX, 0f, 0f));

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, easing);
        fade.Duration = duration;

        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0f, new Vector3(offsetX, 0f, 0f));
        slide.InsertKeyFrame(1f, Vector3.Zero, easing);
        slide.Duration = duration;

        visual.StartAnimation(nameof(visual.Opacity), fade);
        visual.StartAnimation("Translation", slide);
    }

    // -------------------------------------------------------------------------
    // Group 2: Bento Grid Staggered Entrance (35ms/card, max 5, once per session)
    // -------------------------------------------------------------------------
    public static void AnimateStaggeredEntrance(IReadOnlyList<FrameworkElement> cards, ref bool hasPlayedInSession)
    {
        if (cards == null || cards.Count == 0) return;

        if (hasPlayedInSession || !MotionTokens.IsAnimationsEnabled)
        {
            hasPlayedInSession = true;
            foreach (var card in cards)
            {
                var visual = ElementCompositionPreview.GetElementVisual(card);
                ElementCompositionPreview.SetIsTranslationEnabled(card, true);
                visual.Opacity = 1f;
                visual.Properties.InsertVector3("Translation", Vector3.Zero);
            }
            return;
        }

        hasPlayedInSession = true;
        int limit = Math.Min(cards.Count, MotionTokens.MaxStaggerItems);
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            if (i < limit)
            {
                AnimatePageEntrance(card, MotionTokens.PageSlideOffsetPx, MotionTokens.NormalMs, i * MotionTokens.StaggerStepMs);
            }
            else
            {
                var visual = ElementCompositionPreview.GetElementVisual(card);
                ElementCompositionPreview.SetIsTranslationEnabled(card, true);
                visual.Opacity = 1f;
                visual.Properties.InsertVector3("Translation", Vector3.Zero);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Group 3: 3D Flashcard Flip (Y-axis 180 deg, 260ms, Spring damping 0.8)
    // -------------------------------------------------------------------------
    public static async Task AnimateCardFlip3DAsync(FrameworkElement? element, Action swapFaceAction)
    {
        if (element == null)
        {
            swapFaceAction();
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.RotationAngleInDegrees = 0f;
            visual.Scale = Vector3.One;
            swapFaceAction();
            return;
        }

        var compositor = visual.Compositor;
        visual.RotationAxis = new Vector3(0f, 1f, 0f);

        // Apply perspective depth matrix so the Y-axis rotation renders in 3D
        float depth = -1f / 900f;
        visual.TransformMatrix = new Matrix4x4(
            1f, 0f, 0f, 0f,
            0f, 1f, 0f, 0f,
            0f, 0f, 1f, depth,
            0f, 0f, 0f, 1f);

        int halfMs = MotionTokens.FlipMs / 2;
        var easeIn = compositor.CreateCubicBezierEasingFunction(new Vector2(0.4f, 0f), new Vector2(1f, 1f));

        // First half: rotate 0 -> 90 deg
        var firstHalf = compositor.CreateScalarKeyFrameAnimation();
        firstHalf.InsertKeyFrame(0f, 0f);
        firstHalf.InsertKeyFrame(1f, 90f, easeIn);
        firstHalf.Duration = TimeSpan.FromMilliseconds(halfMs);

        visual.StartAnimation(nameof(visual.RotationAngleInDegrees), firstHalf);
        await Task.Delay(halfMs);

        // Swap front/back content at edge-on (90 deg)
        swapFaceAction();

        // Second half: spring from -90 deg -> 0 deg with damping 0.8
        visual.RotationAngleInDegrees = -90f;
        var springRotate = compositor.CreateSpringScalarAnimation();
        springRotate.InitialValue = -90f;
        springRotate.FinalValue = 0f;
        springRotate.DampingRatio = MotionTokens.SpringDampingRatio;
        springRotate.Period = TimeSpan.FromMilliseconds(75);
        visual.StartAnimation(nameof(visual.RotationAngleInDegrees), springRotate);

        await Task.Delay(halfMs + 40);
        visual.TransformMatrix = Matrix4x4.Identity;
    }

    // -------------------------------------------------------------------------
    // Group 4: Connected Animation (Lexicon / Knowledge Graph -> Detail Pane)
    // -------------------------------------------------------------------------
    public static void PrepareConnectedTransition(string key, UIElement? source)
    {
        if (!MotionTokens.IsAnimationsEnabled || source == null || string.IsNullOrWhiteSpace(key)) return;
        try
        {
            ConnectedAnimationService.GetForCurrentView().PrepareToAnimate(key, source);
        }
        catch
        {
            // Safe no-op if source is not yet in visual tree
        }
    }

    public static bool TryStartConnectedTransition(string key, UIElement? destination)
    {
        if (!MotionTokens.IsAnimationsEnabled || destination == null || string.IsNullOrWhiteSpace(key)) return false;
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

    // -------------------------------------------------------------------------
    // Group 5: Micro-Interactions (Hover & Spring Scale 0.97 -> 1.0)
    // -------------------------------------------------------------------------
    public static void AttachInteractiveSpring(FrameworkElement? element, float hoverScale = MotionTokens.HoverScale, float pressScale = MotionTokens.PressScale)
    {
        if (element == null) return;
        DetachInteractiveSpring(element);

        var state = new InteractiveHookState();
        state.Entered = (_, _) => AnimateScaleSpring(element, hoverScale);
        state.Exited = (_, _) => AnimateScaleSpring(element, 1.0f);
        state.Pressed = (_, _) => AnimateScaleSpring(element, pressScale, dampingRatio: 0.85f, periodMs: 40);
        state.Released = (_, _) => AnimateScaleSpring(element, hoverScale);
        state.Unloaded = (_, _) => DetachInteractiveSpring(element);

        element.PointerEntered += state.Entered;
        element.PointerExited += state.Exited;
        element.PointerPressed += state.Pressed;
        element.PointerReleased += state.Released;
        element.PointerCanceled += state.Exited;
        element.PointerCaptureLost += state.Exited;
        element.Unloaded += state.Unloaded;

        InteractiveHooks.Add(element, state);
    }

    public static void DetachInteractiveSpring(FrameworkElement? element)
    {
        if (element == null) return;
        if (InteractiveHooks.TryGetValue(element, out var state))
        {
            if (state.Entered != null) element.PointerEntered -= state.Entered;
            if (state.Exited != null)
            {
                element.PointerExited -= state.Exited;
                element.PointerCanceled -= state.Exited;
                element.PointerCaptureLost -= state.Exited;
            }
            if (state.Pressed != null) element.PointerPressed -= state.Pressed;
            if (state.Released != null) element.PointerReleased -= state.Released;
            if (state.Unloaded != null) element.Unloaded -= state.Unloaded;
            InteractiveHooks.Remove(element);
        }
    }

    public static void AnimateScaleSpring(FrameworkElement element, float targetScale, float dampingRatio = MotionTokens.SpringDampingRatio, int periodMs = 55)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.Scale = new Vector3(targetScale, targetScale, 1f);
            return;
        }

        var compositor = visual.Compositor;
        var spring = compositor.CreateSpringVector3Animation();
        spring.FinalValue = new Vector3(targetScale, targetScale, 1f);
        spring.DampingRatio = dampingRatio;
        spring.Period = TimeSpan.FromMilliseconds(periodMs);
        visual.StartAnimation(nameof(visual.Scale), spring);
    }

    public static void AnimateScale(FrameworkElement element, float targetScale, int durationMs)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        if (!MotionTokens.IsAnimationsEnabled || durationMs <= 0)
        {
            visual.Scale = new Vector3(targetScale, targetScale, 1f);
            return;
        }

        var compositor = visual.Compositor;
        var anim = compositor.CreateVector3KeyFrameAnimation();
        anim.InsertKeyFrame(1f, new Vector3(targetScale, targetScale, 1f),
            compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation(nameof(visual.Scale), anim);
    }

    // -------------------------------------------------------------------------
    // Group 6: Focus Mode, Command Palette & Shimmer Sweep
    // -------------------------------------------------------------------------
    public static void AnimateOpacity(FrameworkElement? element, float targetOpacity, int durationMs = MotionTokens.FocusMs)
    {
        if (element == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(element);

        if (!MotionTokens.IsAnimationsEnabled || durationMs <= 0)
        {
            visual.Opacity = targetOpacity;
            return;
        }

        var compositor = visual.Compositor;
        var anim = compositor.CreateScalarKeyFrameAnimation();
        anim.InsertKeyFrame(1f, targetOpacity,
            compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2));
        anim.Duration = TimeSpan.FromMilliseconds(durationMs);
        visual.StartAnimation(nameof(visual.Opacity), anim);
    }

    public static void AnimateCommandPaletteOpen(FrameworkElement? element)
    {
        if (element == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(element);
        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.Opacity = 1f;
            visual.Scale = Vector3.One;
            return;
        }

        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2);
        var duration = TimeSpan.FromMilliseconds(MotionTokens.FastMs);

        visual.Opacity = 0f;
        visual.Scale = new Vector3(MotionTokens.CommandPaletteInitialScale, MotionTokens.CommandPaletteInitialScale, 1f);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, easing);
        fade.Duration = duration;

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, new Vector3(MotionTokens.CommandPaletteInitialScale, MotionTokens.CommandPaletteInitialScale, 1f));
        scale.InsertKeyFrame(1f, Vector3.One, easing);
        scale.Duration = duration;

        visual.StartAnimation(nameof(visual.Opacity), fade);
        visual.StartAnimation(nameof(visual.Scale), scale);
    }

    public static void AnimateSplashLogoEntrance(FrameworkElement? element)
    {
        if (element == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.Opacity = 1f;
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            return;
        }

        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2);
        var duration = TimeSpan.FromMilliseconds(MotionTokens.SplashLogoMs);

        visual.Opacity = 0f;
        visual.Properties.InsertVector3("Translation", new Vector3(0f, 6f, 0f));

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, easing);
        fade.Duration = duration;

        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0f, new Vector3(0f, 6f, 0f));
        slide.InsertKeyFrame(1f, Vector3.Zero, easing);
        slide.Duration = duration;

        visual.StartAnimation(nameof(visual.Opacity), fade);
        visual.StartAnimation("Translation", slide);
    }

    public static void AnimateSplashStaggeredEntrance(
        FrameworkElement? logoBadge,
        FrameworkElement? pulseRing,
        FrameworkElement? titleRow,
        FrameworkElement? tagline,
        FrameworkElement? statusContainer)
    {
        AnimateSplashElement(logoBadge, 0, fromScale: 0.90f, slideY: 8f);
        AnimateSplashElement(titleRow, 65, fromScale: 0.96f, slideY: 8f);
        AnimateSplashElement(tagline, 115, fromScale: 1.0f, slideY: 6f);
        AnimateSplashElement(statusContainer, 155, fromScale: 1.0f, slideY: 6f);

        if (pulseRing == null) return;
        var ringVisual = ElementCompositionPreview.GetElementVisual(pulseRing);
        if (!MotionTokens.IsAnimationsEnabled)
        {
            ringVisual.Opacity = 0.25f;
            return;
        }

        var compositor = ringVisual.Compositor;
        ringVisual.CenterPoint = new Vector3((float)(pulseRing.Width / 2.0), (float)(pulseRing.Height / 2.0), 0f);
        if (ringVisual.CenterPoint == Vector3.Zero)
        {
            ringVisual.CenterPoint = new Vector3(42f, 42f, 0f);
        }

        var pulseOpacity = compositor.CreateScalarKeyFrameAnimation();
        pulseOpacity.InsertKeyFrame(0f, 0.12f);
        pulseOpacity.InsertKeyFrame(0.5f, 0.42f);
        pulseOpacity.InsertKeyFrame(1f, 0.12f);
        pulseOpacity.Duration = TimeSpan.FromMilliseconds(1800);
        pulseOpacity.IterationBehavior = Microsoft.UI.Composition.AnimationIterationBehavior.Forever;

        var pulseScale = compositor.CreateVector3KeyFrameAnimation();
        pulseScale.InsertKeyFrame(0f, new Vector3(0.94f, 0.94f, 1f));
        pulseScale.InsertKeyFrame(0.5f, new Vector3(1.06f, 1.06f, 1f));
        pulseScale.InsertKeyFrame(1f, new Vector3(0.94f, 0.94f, 1f));
        pulseScale.Duration = TimeSpan.FromMilliseconds(1800);
        pulseScale.IterationBehavior = Microsoft.UI.Composition.AnimationIterationBehavior.Forever;

        ringVisual.StartAnimation(nameof(ringVisual.Opacity), pulseOpacity);
        ringVisual.StartAnimation(nameof(ringVisual.Scale), pulseScale);
    }

    public static void StopSplashPulse(FrameworkElement? pulseRing)
    {
        if (pulseRing == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(pulseRing);
        visual.StopAnimation(nameof(visual.Opacity));
        visual.StopAnimation(nameof(visual.Scale));
    }

    private static void AnimateSplashElement(FrameworkElement? element, int delayMs, float fromScale, float slideY)
    {
        if (element == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(element);
        ElementCompositionPreview.SetIsTranslationEnabled(element, true);

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.Opacity = 1f;
            visual.Scale = Vector3.One;
            visual.Properties.InsertVector3("Translation", Vector3.Zero);
            return;
        }

        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2);
        var duration = TimeSpan.FromMilliseconds(MotionTokens.SplashLogoMs);
        var delay = TimeSpan.FromMilliseconds(delayMs);

        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        visual.Opacity = 0f;
        visual.Scale = new Vector3(fromScale, fromScale, 1f);
        visual.Properties.InsertVector3("Translation", new Vector3(0f, slideY, 0f));

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f, easing);
        fade.Duration = duration;
        fade.DelayTime = delay;

        var slide = compositor.CreateVector3KeyFrameAnimation();
        slide.InsertKeyFrame(0f, new Vector3(0f, slideY, 0f));
        slide.InsertKeyFrame(1f, Vector3.Zero, easing);
        slide.Duration = duration;
        slide.DelayTime = delay;

        visual.StartAnimation(nameof(visual.Opacity), fade);
        visual.StartAnimation("Translation", slide);

        if (Math.Abs(fromScale - 1f) > 0.001f)
        {
            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(0f, new Vector3(fromScale, fromScale, 1f));
            scale.InsertKeyFrame(1f, Vector3.One, easing);
            scale.Duration = duration;
            scale.DelayTime = delay;
            visual.StartAnimation(nameof(visual.Scale), scale);
        }
    }

    public static void AnimateSplashExit(FrameworkElement? element)
    {
        if (element == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(element);

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.Opacity = 0f;
            return;
        }

        var compositor = visual.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(MotionTokens.EaseOutControl1, MotionTokens.EaseOutControl2);
        var duration = TimeSpan.FromMilliseconds(MotionTokens.NormalMs);

        if (element.ActualWidth > 0 && element.ActualHeight > 0)
        {
            visual.CenterPoint = new Vector3((float)(element.ActualWidth / 2.0), (float)(element.ActualHeight / 2.0), 0f);
        }

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(1f, 0f, easing);
        fade.Duration = duration;

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, Vector3.One);
        scale.InsertKeyFrame(1f, new Vector3(1.03f, 1.03f, 1f), easing);
        scale.Duration = duration;

        visual.StartAnimation(nameof(visual.Opacity), fade);
        visual.StartAnimation(nameof(visual.Scale), scale);
    }

    public static void StartShimmerSweep(FrameworkElement? shimmerBar, double containerWidth)
    {
        if (shimmerBar == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(shimmerBar);
        ElementCompositionPreview.SetIsTranslationEnabled(shimmerBar, true);

        if (!MotionTokens.IsAnimationsEnabled)
        {
            visual.StopAnimation("Translation");
            visual.Opacity = 0f;
            return;
        }

        float span = (float)Math.Max(containerWidth, 240.0);
        visual.Opacity = 1f;
        var compositor = visual.Compositor;
        var sweep = compositor.CreateVector3KeyFrameAnimation();
        sweep.InsertKeyFrame(0f, new Vector3(-span * 0.6f, 0f, 0f));
        sweep.InsertKeyFrame(1f, new Vector3(span * 1.2f, 0f, 0f), compositor.CreateLinearEasingFunction());
        sweep.Duration = TimeSpan.FromMilliseconds(MotionTokens.ShimmerCycleMs);
        sweep.IterationBehavior = AnimationIterationBehavior.Forever;
        visual.StartAnimation("Translation", sweep);
    }

    public static void StopShimmerSweep(FrameworkElement? shimmerBar)
    {
        if (shimmerBar == null) return;
        var visual = ElementCompositionPreview.GetElementVisual(shimmerBar);
        visual.StopAnimation("Translation");
    }
}
