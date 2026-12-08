using FluentAssertions;
using Lexora.Application.Services.Audio;
using Lexora.Domain.Common;

namespace Lexora.Tests.Unit.Phase2;

public class AudioEngineTests
{
    [Theory]
    [InlineData(0.75)]
    [InlineData(1.0)]
    [InlineData(1.25)]
    public void SetPlaybackRatePreset_SupportedRates_ShouldSucceedAndUpdateRate(double rate)
    {
        var state = new AudioPlaybackState();

        var result = state.SetPlaybackRatePreset(rate);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(rate);
        state.PlaybackRate.Should().Be(rate);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    [InlineData(0.0)]
    public void SetPlaybackRatePreset_UnsupportedRate_ShouldFailWithValidationInvalidFormat(double rate)
    {
        var state = new AudioPlaybackState();

        var result = state.SetPlaybackRatePreset(rate);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.ValidationInvalidFormat);
        state.PlaybackRate.Should().Be(1.0);
    }

    [Fact]
    public void SetLoopRange_ValidRange_ShouldEnableLoopAndWrapWhenPositionReachesEnd()
    {
        var state = new AudioPlaybackState();
        var start = TimeSpan.FromSeconds(2);
        var end = TimeSpan.FromSeconds(6);

        var result = state.SetLoopRange(start, end);

        result.IsSuccess.Should().BeTrue();
        state.IsLoopEnabled.Should().BeTrue();
        state.LoopStart.Should().Be(start);
        state.LoopEnd.Should().Be(end);

        state.TryGetLoopWrapTarget(TimeSpan.FromSeconds(4), out _).Should().BeFalse();
        state.TryGetLoopWrapTarget(TimeSpan.FromSeconds(6), out var wrapTarget).Should().BeTrue();
        wrapTarget.Should().Be(start);
    }

    [Theory]
    [InlineData(-1, 3)]
    [InlineData(5, 5)]
    [InlineData(7, 3)]
    public void SetLoopRange_InvalidRange_ShouldFailWithAudioInvalidLoopRange(int startSec, int endSec)
    {
        var state = new AudioPlaybackState();

        var result = state.SetLoopRange(TimeSpan.FromSeconds(startSec), TimeSpan.FromSeconds(endSec));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be(ErrorCodes.AudioInvalidLoopRange);
        state.IsLoopEnabled.Should().BeFalse();
    }

    [Fact]
    public void ClearLoop_ShouldDisableLoop()
    {
        var state = new AudioPlaybackState();
        state.SetLoopRange(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5));

        state.ClearLoop();

        state.IsLoopEnabled.Should().BeFalse();
        state.LoopStart.Should().BeNull();
        state.LoopEnd.Should().BeNull();
    }
}
