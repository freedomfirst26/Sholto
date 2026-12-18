using Sholto.App.Audio;
using Sholto.App.Decks;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>The BEAT arrows' target: which beat effect is selected, how halving and doubling walk its length, and that the
/// length reaches the effect's Beats parameter and the bus.</summary>
public class BeatFxLengthsTests
{
    private static readonly Origin ArrowOrigin = new(InterfaceIds.Bench, "test", "beat.arrow");

    private readonly FakeEffects _effects = new();
    private readonly DeckSessionRig _rig;
    private readonly BeatFxLengths _lengths;
    private readonly RecordingHandler<BeatFxLengthChanged> _events = new();

    public BeatFxLengthsTests()
    {
        _rig = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create(), effects: _effects));
        var pair = new DeckPair(_rig.Session, _rig.Session);
        _lengths = new BeatFxLengths(pair, _rig.Bus);
        _rig.Bus.Subscribe(_events);
    }

    [Fact]
    public void Doubling_roll_walks_up_from_a_quarter_beat_and_stops_at_four_beats()
    {
        _lengths.Select(0, "roll");
        for (int i = 0; i < 6; i++) _lengths.Step(-1, +1);

        Assert.Equal([("roll", 1, 0.5), ("roll", 1, 1.0), ("roll", 1, 2.0), ("roll", 1, 4.0), ("roll", 1, 4.0), ("roll", 1, 4.0)],
            _effects.BeatsSet.Select(s => (s.Effect, s.Param, s.Value)));
        Assert.Equal(new BeatFxLengthChanged(0, "roll", 4.0), _events.Received[^1]);
    }

    [Fact]
    public void Halving_trans_stops_at_a_sixteenth_and_doubling_stops_at_one_beat()
    {
        _lengths.Select(0, "trans");
        for (int i = 0; i < 4; i++) _lengths.Step(0, -1);
        Assert.Equal(0.0625, _effects.BeatsSet[^1].Value);

        for (int i = 0; i < 6; i++) _lengths.Step(0, +1);
        Assert.Equal(1.0, _effects.BeatsSet[^1].Value);
    }

    [Fact]
    public void The_arrows_steer_the_effect_selected_last_and_each_effect_keeps_its_own_length()
    {
        _lengths.Select(0, "echo");
        _lengths.Step(-1, -1);          // echo 1/2 -> 1/4
        _lengths.Select(0, "trans");
        _lengths.Step(-1, +1);          // trans 1/4 -> 1/2
        _lengths.Select(0, "echo");

        Assert.Equal(new BeatFxLengthChanged(0, "echo", 0.25), _events.Received[^1]);
        Assert.Equal([("echo", 0.25), ("trans", 0.5)], _effects.BeatsSet.Select(s => (s.Effect, s.Value)));
    }

    [Fact]
    public void Selecting_an_effect_with_no_beats_parameter_does_nothing()
    {
        _events.Received.Clear();
        _lengths.Select(0, "filter");
        _lengths.Step(-1, +1);

        Assert.Empty(_events.Received);
        Assert.Empty(_effects.BeatsSet);
    }

    [Fact]
    public void The_arrows_command_halves_or_doubles_through_the_handler()
    {
        var handler = new BeatFxCommandHandlers(_lengths);
        _lengths.Select(0, "roll");

        handler.Handle(new ChangeBeatFxLength(-1, -1, ArrowOrigin));

        Assert.Equal(0.125, _effects.BeatsSet.Single().Value);
    }

    private sealed class FakeEffects : IDeckEffects
    {
        public List<(string Effect, int Param, double Value)> BeatsSet { get; } = [];

        public IReadOnlyList<IDeckEffectInfo> Effects { get; } =
        [
            new Info("echo", 0.125, 4.0, 0.5),
            new Info("roll", 0.0625, 4.0, 0.25),
            new Info("trans", 0.0625, 1.0, 0.25),
            new Info("filter", 0.0, 1.0, 0.5, beats: false),
        ];

        public bool EchoActive => false;

        public void SetParam(string effectId, int paramId, double value) => BeatsSet.Add((effectId, paramId, value));

        public void SetEq(int band, double value) { }

        public void SetFilter(double position) { }

        public void SetEcho(bool on) { }

        public void ResetEcho() { }

        private sealed class Info(string id, double min, double max, double def, bool beats = true) : IDeckEffectInfo
        {
            private readonly EffectParam[] _params = beats ? [new(1, "Beats", min, max, def, EffectParamCurve.Linear)] : [];

            public string EffectId { get; } = id;

            public ReadOnlySpan<EffectParam> Params => _params;
        }
    }
}
