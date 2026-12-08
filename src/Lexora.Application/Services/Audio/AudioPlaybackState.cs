using Lexora.Domain.Common;

namespace Lexora.Application.Services.Audio;

/// <summary>
/// Pure, platform-agnostic state and validation engine for audio playback rate presets and A-B looping.
/// </summary>
public sealed class AudioPlaybackState
{
    public static readonly double[] DefaultSupportedRates = [0.75, 1.0, 1.25];

    public double PlaybackRate { get; set; } = 1.0;
    public TimeSpan? LoopStart { get; private set; }
    public TimeSpan? LoopEnd { get; private set; }
    public bool IsLoopEnabled => LoopStart.HasValue && LoopEnd.HasValue && LoopEnd.Value > LoopStart.Value;
    public IReadOnlyList<double> SupportedRates => DefaultSupportedRates;

    public Result<bool, AppError> SetLoopRange(TimeSpan start, TimeSpan end)
    {
        if (start < TimeSpan.Zero || end <= start)
        {
            return Result<bool, AppError>.Failure(AppError.Create(ErrorCodes.AudioInvalidLoopRange));
        }

        LoopStart = start;
        LoopEnd = end;
        return Result<bool, AppError>.Success(true);
    }

    public void ClearLoop()
    {
        LoopStart = null;
        LoopEnd = null;
    }

    public Result<double, AppError> SetPlaybackRatePreset(double rate)
    {
        if (!DefaultSupportedRates.Any(r => Math.Abs(r - rate) < 0.001))
        {
            return Result<double, AppError>.Failure(AppError.Create(ErrorCodes.ValidationInvalidFormat));
        }

        PlaybackRate = rate;
        return Result<double, AppError>.Success(rate);
    }

    public bool TryGetLoopWrapTarget(TimeSpan currentPosition, out TimeSpan loopStart)
    {
        if (IsLoopEnabled && currentPosition >= LoopEnd!.Value)
        {
            loopStart = LoopStart!.Value;
            return true;
        }

        loopStart = default;
        return false;
    }
}
