using Windows.UI.ViewManagement;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// Centralizes OS-respectful motion timing (150-250ms) and automatically disables
/// animations when Windows "Show animations" is turned off.
/// </summary>
public static class MotionHelper
{
    private static readonly UISettings UiSettings = new();

    public static bool IsAnimationEnabled
    {
        get
        {
            try
            {
                return UiSettings.AnimationsEnabled;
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
                return UiSettings.AdvancedEffectsEnabled;
            }
            catch
            {
                return true;
            }
        }
    }

    public static TimeSpan GetDuration(int milliseconds = 200)
    {
        if (!IsAnimationEnabled)
        {
            return TimeSpan.Zero;
        }

        var clamped = Math.Clamp(milliseconds, 150, 250);
        return TimeSpan.FromMilliseconds(clamped);
    }
}
