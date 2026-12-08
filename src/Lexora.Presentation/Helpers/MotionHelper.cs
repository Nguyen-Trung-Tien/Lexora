using Lexora.Presentation.Motion;

namespace Lexora.Presentation.Helpers;

/// <summary>
/// Compatibility facade delegating to <see cref="MotionTokens"/>.
/// </summary>
public static class MotionHelper
{
    public static bool IsAnimationEnabled => MotionTokens.IsAnimationsEnabled;
    public static bool IsTransparencyEnabled => MotionTokens.IsTransparencyEnabled;

    public static TimeSpan GetDuration(int milliseconds = 200)
        => MotionTokens.GetDuration(milliseconds);
}
