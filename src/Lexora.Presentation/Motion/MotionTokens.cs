using System.Numerics;
using Windows.UI.ViewManagement;

namespace Lexora.Presentation.Motion;

/// <summary>
/// Centralized 60fps WinUI 3 Composition motion tokens and OS Reduced-Motion guard.
/// </summary>
public static class MotionTokens
{
    private static readonly UISettings? SharedUiSettings = CreateUiSettings();

    public const int FastMs = 150;          // Command Palette, quick press
    public const int NormalMs = 180;        // 6-Hub page transitions, Splash cross-fade
    public const int FocusMs = 200;         // Focus Mode sidebar & bar dimming
    public const int SplashLogoMs = 260;    // Splash logo scale-in + fade-in
    public const int FlipMs = 260;          // 3D Flashcard flip
    public const int StaggerStepMs = 35;    // Bento grid card stagger step
    public const int MaxStaggerItems = 5;   // Cap stagger at first 5 cards
    public const int ShimmerCycleMs = 1400; // Shimmer light sweep duration

    public const float PageSlideOffsetPx = 14f;
    public const float PressScale = 0.97f;
    public const float HoverScale = 1.012f;
    public const float CommandPaletteInitialScale = 0.96f;
    public const float SpringDampingRatio = 0.8f;

    public static readonly Vector2 EaseOutControl1 = new(0.1f, 0.9f);
    public static readonly Vector2 EaseOutControl2 = new(0.2f, 1.0f);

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

    public static bool IsTransparencyEnabled
    {
        get
        {
            try
            {
                return SharedUiSettings?.AdvancedEffectsEnabled ?? true;
            }
            catch
            {
                return true;
            }
        }
    }

    public static TimeSpan GetDuration(int milliseconds)
        => IsAnimationsEnabled && milliseconds > 0
            ? TimeSpan.FromMilliseconds(milliseconds)
            : TimeSpan.Zero;

    private static UISettings? CreateUiSettings()
    {
        try { return new UISettings(); }
        catch { return null; }
    }
}
