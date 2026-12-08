using Lexora.Application.DTOs;
using Lexora.Domain.Common;

namespace Lexora.Application.Interfaces;

public interface IAudioPlayerService
{
    double PlaybackRate { get; set; }
    TimeSpan? LoopStart { get; }
    TimeSpan? LoopEnd { get; }
    bool IsLoopEnabled { get; }
    IReadOnlyList<double> SupportedRates { get; }

    Task PlayPronunciationAsync(string term, string accent = "uk", double? rate = null);
    void Stop();
    VoiceResolutionResult ResolveVoice(string accentOrLocale);
    IReadOnlyList<VoiceDescriptor> GetAvailableVoices();
    Result<bool, AppError> SetLoopRange(TimeSpan start, TimeSpan end);
    void ClearLoop();
    Result<double, AppError> SetPlaybackRatePreset(double rate);

    event EventHandler<VoiceResolutionResult>? FallbackVoiceUsed;
}

/// <summary>
/// v2.0 Audio Playback contract alias extending <see cref="IAudioPlayerService"/>.
/// </summary>
public interface IAudioPlaybackService : IAudioPlayerService
{
}
