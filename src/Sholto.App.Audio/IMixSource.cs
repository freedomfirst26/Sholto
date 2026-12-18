using SoundFlow.Abstracts;

namespace Sholto.App.Audio;

/// <summary>
/// A source of post-EQ stereo for <see cref="CueOutputRouter"/> to pull and mix.
/// <see cref="Deck"/> is the only production implementation; the narrow surface
/// (exactly the three members <see cref="CueOutputRouter"/> uses) is what lets a
/// test harness feed the router synthetic sources with no real deck behind them.
/// </summary>
public interface IMixSource
{
    /// <summary>The component to pull post-EQ, full-level stereo from via
    /// <see cref="SoundComponent.Process"/> (fader NOT applied — see
    /// <see cref="MasterGain"/>).</summary>
    SoundComponent Component { get; }

    /// <summary>PFL cue selection — true if this source is summed into the
    /// headphone (ch3-4) mix at full level, pre-fader.</summary>
    bool CueActive { get; }

    /// <summary>Master-path gain (channel × crossfade), applied to ch1-2.</summary>
    float MasterGain { get; }

    /// <summary>Told by <see cref="CueOutputRouter"/>, once per buffer on the audio thread, the post-fader peak of what this
    /// source put on the master (linear, 0 when it was silent). Must not allocate or lock. Default: ignored.</summary>
    void ReportPostFaderPeak(float peak) { }
}
