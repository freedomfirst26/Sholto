using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.TestSupport;

namespace Sholto.App.Tests;

internal sealed class MagnetSim
{
    public DeckSessionRig D1, D2;
    public SettableFrameClock Clock = new();
    public StubJogRecency Rec = new();
    public MagnetSnap M;
    public List<string> Links = new();
    public List<(int deck, double sec, double t)> Seeks = new();
    public double T;
    public MagnetSim(double bpm1, double pos1, double bpm2, double pos2, double range = 0.16, MagnetismOptions? opt = null)
    {
        var rig = new PhaseDeckRig();
        D1 = rig.Create(bpm1, 0.5, pos1);
        D2 = rig.Create(bpm2, 0.5, pos2);
        D1.Session.SetTempoRange(range);
        D2.Session.SetTempoRange(range);
        Wire(D1, 1); Wire(D2, 2);
        M = new MagnetSnap(new MagnetSimDecks(D1.Session, D2.Session), Rec, new BeatPositionReader(), Clock,
            Options.Create(opt ?? new MagnetismOptions()), new RecordingLogFactory().Create("Magnet"), new BarPhaseError());
        M.LinkChanged += l => Links.Add($"{T:F3}s {l}");
    }
    private void Wire(DeckSessionRig r, int n)
    {
        var p = (ScriptedPorts)r.Ports;
        p.Spy.OnSeek = s => { p.ScriptedPlayhead.PositionFrames += (long)Math.Round(s * 48000); Seeks.Add((n, s, T)); };
    }
    public void Step(double ms = 16)
    {
        T += ms / 1000;
        Clock.Now += TimeSpan.FromMilliseconds(ms);
        Adv(D1, ms); Adv(D2, ms);
        M.Update();
    }
    public void Run(double seconds) { for (double t = 0; t < seconds; t += 0.016) Step(); }
    private static void Adv(DeckSessionRig r, double ms)
    {
        var s = r.Session;
        if (!s.Loading.IsPlaying) return;
        double rate = s.EffectiveBpm / s.SourceBpm;
        ((ScriptedPorts)r.Ports).ScriptedPlayhead.PositionFrames += (long)Math.Round(ms / 1000 * rate * 48000);
    }
    public double ErrMs()
    {
        var bp = new BeatPositionReader();
        var p1 = bp.Read(D1.Session); var p2 = bp.Read(D2.Session);
        return p1.Valid && p2.Valid ? new BarPhaseError().Ms(p2, p1, D1.Session.EffectiveBpm) : double.NaN;
    }
    public void Jog(int deck, double nudgeSec)
    {
        Rec.LastJoggedDeck = deck; Rec.LastJogAt = Clock.Now;
        if (deck == 1) Rec.LastJogAt1 = Clock.Now; else Rec.LastJogAt2 = Clock.Now;
        var r = deck == 1 ? D1 : D2;
        ((ScriptedPorts)r.Ports).ScriptedPlayhead.PositionFrames += (long)Math.Round(nudgeSec * 48000);
    }
}

