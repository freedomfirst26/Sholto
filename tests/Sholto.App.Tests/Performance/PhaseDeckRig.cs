using Sholto.App.Analysis.Analyzers;
using Sholto.Data;
using Sholto.TestSupport;

namespace Sholto.App.Tests;

/// <summary>Builds deck sessions with a beat grid at a scripted position, for the phase meter and link tests.</summary>
internal sealed class PhaseDeckRig
{
    /// <summary>A deck at <paramref name="bpm"/> with beats from <paramref name="firstBeat"/> (4 per bar), playing, at the given position.</summary>
    public DeckSessionRig Create(double bpm, double firstBeat, double positionSeconds, bool withBeats = true)
    {
        double period = 60.0 / bpm;
        var beats = withBeats ? Enumerable.Range(0, 800).Select(i => firstBeat + i * period).ToArray() : [];
        var downbeats = withBeats ? Enumerable.Range(0, 200).Select(i => firstBeat + i * 4 * period).ToArray() : [];
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        ports.ScriptedLoading.Analysis.Set(new BasicAnalysis(
            new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: 48000),
            Bpm: bpm, BeatTimes: beats, DownbeatTimes: downbeats));
        ports.ScriptedPlayhead.PositionFrames = (long)Math.Round(positionSeconds * 48000);
        var rig = new DeckSessionRig(ports);
        rig.Session.SetTempoRange(0.16);
        ports.Spy.Play();
        // The session follows the audio deck on its per-frame sync (as in the app), so the rig takes that step.
        rig.Session.SyncPlayPosition();
        return rig;
    }
}
