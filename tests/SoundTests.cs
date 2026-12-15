using System;
using System.Linq;
using JuegoChoques.Audio;
using Xunit;

namespace JuegoChoques.Tests;

public class SoundTests
{
    public static TheoryData<string, float[]> Clips() => new()
    {
        { "engine", SoundSynth.Engine() },
        { "wind", SoundSynth.Wind() },
        { "crash", SoundSynth.Crash(100) },
        { "mission", SoundSynth.MissionCue() },
    };

    [Theory]
    [MemberData(nameof(Clips))]
    public void Clips_are_audible_and_never_clip(string name, float[] data)
    {
        Assert.NotEmpty(data);
        float peak = data.Max(Math.Abs);
        Assert.True(peak is > 0.5f and <= 1f, $"{name} peak {peak}");
        Assert.DoesNotContain(data, float.IsNaN);
    }

    [Fact]
    public void Engine_loop_joins_without_a_click()
    {
        float[] data = SoundSynth.Engine();
        Assert.True(Math.Abs(data[^1] - data[0]) < 0.1f);
    }

    [Fact]
    public void Same_seed_gives_the_same_crash()
    {
        Assert.Equal(SoundSynth.Crash(5), SoundSynth.Crash(5));
        Assert.NotEqual(SoundSynth.Crash(5), SoundSynth.Crash(6));
    }

    [Fact]
    public void Engine_pitch_rises_with_speed()
    {
        Assert.Equal(0.6f, AudioMix.EnginePitch(0f, 30f, 0f), 3);
        Assert.True(AudioMix.EnginePitch(30f, 30f, 1f) > AudioMix.EnginePitch(15f, 30f, 1f));
        Assert.Equal(AudioMix.EnginePitch(30f, 30f, 0f), AudioMix.EnginePitch(90f, 30f, 0f));
    }

    [Fact]
    public void Wind_grows_with_speed()
    {
        Assert.True(AudioMix.WindVolume(30f, 30f) > AudioMix.WindVolume(10f, 30f));
        Assert.True(AudioMix.WindVolume(0f, 30f) > 0f);
    }

    [Theory]
    [InlineData(0.5f, 0f)]
    [InlineData(2f, 0.29f)]
    [InlineData(20f, 1f)]
    [InlineData(60f, 1f)]
    public void Crash_volume_scales_with_impact(float speed, float expected)
    {
        Assert.Equal(expected, AudioMix.CrashVolume(speed), 2);
    }
}
