using System.IO;
using Lexora.Application.DTOs;
using Lexora.Application.Interfaces;
using Lexora.Application.Services.Audio;
using Lexora.Domain.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI.Dispatching;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;

namespace Lexora.Presentation.Services;

/// <summary>
/// Windows-native TTS and cached-audio pronunciation service.
///
/// THREADING CONTRACT:
///   SpeechSynthesizer is a WinRT STA COM object � must be constructed and used
///   exclusively on the UI thread. All synthesis work is dispatched to the UI
///   thread via _dispatcherQueue. Only cache I/O uses ConfigureAwait(false).
/// </summary>
public class WindowsAudioPlayerService : IAudioPlaybackService, IDisposable
{
    private readonly AudioPlaybackState _playbackState = new();
    private readonly IAudioStorageService _audioStorage;
    private readonly IUserPreferencesService _preferencesService;
    private readonly IPronunciationVoiceResolver _voiceResolver;
    private readonly ILogger<WindowsAudioPlayerService> _logger;
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly MediaPlayer _mediaPlayer;
    private readonly SemaphoreSlim _audioSemaphore = new(1, 1);
    private readonly EventHandler<UserPreferences> _preferencesChangedHandler;
    private MediaSource? _currentMediaSource;
    private IDisposable? _currentStream;
    private bool _disposed;
    private int _playRequestVersion;

    public double PlaybackRate
    {
        get => _playbackState.PlaybackRate;
        set => _playbackState.PlaybackRate = value;
    }
    public TimeSpan? LoopStart => _playbackState.LoopStart;
    public TimeSpan? LoopEnd => _playbackState.LoopEnd;
    public bool IsLoopEnabled => _playbackState.IsLoopEnabled;
    public IReadOnlyList<double> SupportedRates => _playbackState.SupportedRates;

    public event EventHandler<VoiceResolutionResult>? FallbackVoiceUsed;

    public WindowsAudioPlayerService(
        IAudioStorageService audioStorage,
        IUserPreferencesService preferencesService,
        IPronunciationVoiceResolver voiceResolver,
        DispatcherQueue dispatcherQueue,
        ILogger<WindowsAudioPlayerService>? logger = null)
    {
        _audioStorage = audioStorage;
        _preferencesService = preferencesService;
        _voiceResolver = voiceResolver;
        _dispatcherQueue = dispatcherQueue;
        _logger = logger ?? NullLogger<WindowsAudioPlayerService>.Instance;
        _mediaPlayer = new MediaPlayer();
        _mediaPlayer.PlaybackSession.PositionChanged += OnPlaybackPositionChanged;

        PlaybackRate = _preferencesService.GetPreferences().SpeechRate;
        _preferencesChangedHandler = (_, prefs) => PlaybackRate = prefs.SpeechRate;
        _preferencesService.PreferencesChanged += _preferencesChangedHandler;
    }

    public VoiceResolutionResult ResolveVoice(string accentOrLocale)
        => _voiceResolver.ResolveVoice(accentOrLocale);

    public IReadOnlyList<VoiceDescriptor> GetAvailableVoices()
        => _voiceResolver.GetAvailableVoices();

    public async Task PlayPronunciationAsync(string term, string accent = "uk", double? rate = null)
    {
        if (string.IsNullOrWhiteSpace(term) || _disposed) return;

        int requestVersion = Interlocked.Increment(ref _playRequestVersion);

        // Immediately silence any active stream so rapid clicks never overlap
        try { StopInternal(); }
        catch (Exception ex) { _logger.LogDebug(ex, "Pre-play StopInternal() failed."); }

        var safeTerm = term.Trim();
        if (safeTerm.Length > 500)
            safeTerm = safeTerm[..500];

        double effectiveRate = Math.Clamp(rate ?? PlaybackRate, 0.5, 2.0);

        var resolution = _voiceResolver.ResolveVoice(accent);
        if (resolution.IsFallback)
        {
            try { FallbackVoiceUsed?.Invoke(this, resolution); }
            catch (Exception ex) { _logger.LogDebug(ex, "FallbackVoiceUsed event handler threw."); }
        }

        // No ConfigureAwait(false) � preserve context for UI dispatch
        await _audioSemaphore.WaitAsync();
        try
        {
            if (_disposed || requestVersion != Volatile.Read(ref _playRequestVersion)) return;

            StopInternal();
            _mediaPlayer.PlaybackSession.PlaybackRate = effectiveRate;

            // 1. Try cached human audio
            var cachedPath = _audioStorage.GetCachedAudioPath(safeTerm, resolution.RequestedLocale);
            if (cachedPath != null && File.Exists(cachedPath))
            {
                var bytes = await File.ReadAllBytesAsync(cachedPath).ConfigureAwait(false);
                if (_disposed || requestVersion != Volatile.Read(ref _playRequestVersion)) return;

                var mimeType = cachedPath.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ? "audio/mpeg" : "audio/wav";
                var stream = new MemoryStream(bytes).AsRandomAccessStream();
                var mediaSource = MediaSource.CreateFromStream(stream, mimeType);
                _currentMediaSource = mediaSource;
                _currentStream = stream;
                _mediaPlayer.Source = mediaSource;
                _mediaPlayer.Play();
                return;
            }

            // 2. Synthesize via TTS on UI thread (SpeechSynthesizer is WinRT STA)
            await SynthesizeOnUIThreadAsync(safeTerm, resolution, effectiveRate, requestVersion);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlayPronunciationAsync failed for term='{Term}' accent='{Accent}'.", safeTerm, accent);
        }
        finally
        {
            _audioSemaphore.Release();
        }
    }

    private async Task SynthesizeOnUIThreadAsync(string term, VoiceResolutionResult resolution, double rate, int requestVersion)
    {
        if (_disposed || requestVersion != Volatile.Read(ref _playRequestVersion))
        {
            return;
        }

        var tcs = new TaskCompletionSource<SpeechSynthesisStream>(TaskCreationOptions.RunContinuationsAsynchronously);

        bool enqueued = _dispatcherQueue.TryEnqueue(async () =>
        {
            try
            {
                if (_disposed || requestVersion != Volatile.Read(ref _playRequestVersion))
                {
                    tcs.TrySetCanceled();
                    return;
                }

                using var synth = new SpeechSynthesizer();
                if (resolution.Voice != null)
                {
                    var match = SpeechSynthesizer.AllVoices
                        .FirstOrDefault(v => string.Equals(v.Id, resolution.Voice.Id, StringComparison.OrdinalIgnoreCase));
                    if (match != null)
                        synth.Voice = match;
                }
                synth.Options.SpeakingRate = rate;
                var stream = await synth.SynthesizeTextToStreamAsync(term);
                tcs.TrySetResult(stream);
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
            }
        });

        if (!enqueued)
        {
            _logger.LogWarning("DispatcherQueue.TryEnqueue failed - UI thread may be shut down.");
            tcs.TrySetCanceled();
            return;
        }

        SpeechSynthesisStream stream;
        try
        {
            stream = await tcs.Task;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SpeechSynthesizer failed for '{Term}'. Voice='{Voice}'.",
                term, resolution.Voice?.DisplayName ?? "default");
            return;
        }

        if (_disposed || requestVersion != Volatile.Read(ref _playRequestVersion))
        {
            stream.Dispose();
            return;
        }

        if (resolution.IsExactMatch)
        {
            try
            {
                // Clone stream for reading so disposing readStream does not dispose the original stream for MediaPlayer
                using var cloneStream = stream.CloneStream();
                using var memStream = new MemoryStream();
                using (var readStream = cloneStream.AsStreamForRead())
                {
                    await readStream.CopyToAsync(memStream).ConfigureAwait(false);
                }
                memStream.Position = 0;
                await _audioStorage.CacheAudioAsync(term, resolution.RequestedLocale, memStream).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to cache audio for '{Term}'.", term);
            }
        }

        if (_disposed || requestVersion != Volatile.Read(ref _playRequestVersion))
        {
            stream.Dispose();
            return;
        }

        stream.Seek(0);
        var mediaSource = MediaSource.CreateFromStream(stream, stream.ContentType);
        _currentMediaSource = mediaSource;
        _currentStream = stream;
        _mediaPlayer.Source = mediaSource;
        _mediaPlayer.Play();
    }

    public void Stop()
    {
        Interlocked.Increment(ref _playRequestVersion);
        try { StopInternal(); }
        catch (Exception ex) { _logger.LogDebug(ex, "Stop() failed."); }
    }

    private void StopInternal()
    {
        _mediaPlayer.Pause();
        _mediaPlayer.Source = null;

        if (_currentMediaSource != null)
        {
            try { _currentMediaSource.Dispose(); } catch { }
            _currentMediaSource = null;
        }

        if (_currentStream != null)
        {
            try { _currentStream.Dispose(); } catch { }
            _currentStream = null;
        }
    }

    public Result<bool, AppError> SetLoopRange(TimeSpan start, TimeSpan end)
        => _playbackState.SetLoopRange(start, end);

    public void ClearLoop()
        => _playbackState.ClearLoop();

    public Result<double, AppError> SetPlaybackRatePreset(double rate)
    {
        var result = _playbackState.SetPlaybackRatePreset(rate);
        if (result.IsSuccess)
        {
            _mediaPlayer.PlaybackSession.PlaybackRate = rate;
        }
        return result;
    }

    private void OnPlaybackPositionChanged(MediaPlaybackSession sender, object args)
    {
        if (_disposed) return;

        if (_playbackState.TryGetLoopWrapTarget(sender.Position, out var loopStart))
        {
            sender.Position = loopStart;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _mediaPlayer.PlaybackSession.PositionChanged -= OnPlaybackPositionChanged;
        _preferencesService.PreferencesChanged -= _preferencesChangedHandler;
        try { StopInternal(); } catch { }
        _mediaPlayer.Dispose();
        _audioSemaphore.Dispose();
        GC.SuppressFinalize(this);
    }
}
