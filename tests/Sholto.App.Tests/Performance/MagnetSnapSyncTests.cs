using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.Data;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.App.Tests;

/// <summary>BEAT SYNC: <see cref="MagnetSnap.SyncTo"/> matches the pressed deck's tempo and phase-aligns its grid to the other deck.</summary>
public class MagnetSnapSyncTests
{
    private sealed class TwoDecks(IDeckSession deck1, IDeckSession deck2) : IDecks
    {
        public IDeckSession Deck1 { get; } = deck1;
        public IDeckSession Deck2 { get; } = deck2;
        public IDeckSession DeckFor(int deck) => deck == 0 ? Deck1 : Deck2;
    }

    private static BasicAnalysis Basic(double bpm, double barSeconds) => new(
        new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: 48000),
        Bpm: bpm,
        BeatTimes: [],
        DownbeatTimes: Enumerable.Range(0, 400).Select(i => i * barSeconds).ToArray());

    private static DeckSessionRig Rig(double bpm, double barSeconds, double positionSeconds)
    {
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        ports.Loading.Analysis.Set(Basic(bpm, barSeconds));
        ports.ScriptedPlayhead.PositionFrames = (long)Math.Round(positionSeconds * 48000);
        var rig = new DeckSessionRig(ports);
        rig.Session.SetTempoRange(0.16);
        return rig;
    }

    [Fact]
    public void Sync_gives_both_decks_the_same_tempo_and_the_same_grid_phase()
    {
        // Deck 1 is 128 BPM (bars of 1.875 s) at 0.725 s past a bar line; deck 2 is 120 BPM (2 s bars) at 5.3 s.
        var reference = Rig(128, 1.875, 9.375 + 0.725);
        var synced = Rig(120, 2.0, 5.3);
        ((ScriptedPorts)reference.Ports).Spy.Play();
        ((ScriptedPorts)synced.Ports).Spy.Play();
        var magnet = new MagnetSnap(new TwoDecks(reference.Session, synced.Session), null!, new BeatPositionReader(), new ManualFrameClock(),
            Options.Create(new MagnetismOptions()), new RecordingLogFactory().Create("Magnet"), new BarPhaseError());

        Assert.True(magnet.SyncTo(1));

        Assert.Equal(reference.Session.EffectiveBpm, synced.Session.EffectiveBpm, 3);
        double rate = synced.Session.EffectiveBpm / 120.0;
        double moved = 5.3 + ((ScriptedPorts)synced.Ports).Spy.LastSeekRelativeSeconds!.Value;
        double wallPhaseSynced = (moved - 6.0) / rate;
        Assert.Equal(0.725, wallPhaseSynced, 3);
    }
}
