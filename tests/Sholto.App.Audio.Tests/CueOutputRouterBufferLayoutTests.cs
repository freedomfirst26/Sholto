using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>Pins the 4ch buffer layout [masterL, masterR, cueL, cueR] with distinct known levels, so a swap of master and cue cannot slip in.</summary>
public class CueOutputRouterBufferLayoutTests
{
    private readonly CueOutputRouter _router = new(
        new MiniAudioEngine(),
        new AudioFormat { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 },
        [],
        timingEnabled: false,
        new Sholto.App.Audio.Recording.NullMasterTap());

    [Fact]
    public void Known_levels_land_master_in_0_1_and_cue_in_2_3_with_cue_off_the_master_indices()
    {
        var buf = new float[4];
        // Deck A: master only (L .1, R .2). Deck B: cue only (L .4, R .8). Distinct levels so any swap shows.
        _router.MixDeckInto(buf, [0.1f, 0.2f], 1, 4, masterGain: 1f, cueGain: 0f);
        _router.MixDeckInto(buf, [0.4f, 0.8f], 1, 4, masterGain: 0f, cueGain: 1f);
        Assert.Equal(0.1f, buf[0]); // master L: only deck A, no cue content
        Assert.Equal(0.2f, buf[1]); // master R
        Assert.Equal(0.4f, buf[2]); // cue L: only deck B, no master content
        Assert.Equal(0.8f, buf[3]); // cue R
    }

    [Fact]
    public void Deck_with_fader_at_zero_and_cue_on_contributes_nothing_to_master_indices()
    {
        var buf = new float[4 * 8];
        float[] stereo = new float[8 * 2];
        for (int i = 0; i < stereo.Length; i++) stereo[i] = 0.5f + i * 0.01f;
        _router.MixDeckInto(buf, stereo, 8, 4, masterGain: 0f, cueGain: 1f);
        for (int f = 0; f < 8; f++)
        {
            Assert.Equal(0f, buf[f * 4]);
            Assert.Equal(0f, buf[f * 4 + 1]);
            Assert.NotEqual(0f, buf[f * 4 + 2]); // it is on the cue bus
            Assert.NotEqual(0f, buf[f * 4 + 3]);
        }
    }
}
