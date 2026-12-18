using Microsoft.Extensions.Options;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>
/// One deck's post-mix effect chain, as an ORDERED list of factories rather
/// than hardcoded types. <see cref="Deck.AttachEngine"/> walks this in order
/// and adds each built modifier to the deck's mixer — order is the chain
/// order (EQ → filter → echo today), because SoundFlow's own
/// <c>SoundComponent.Process</c> iterates its modifier array in the order
/// modifiers were added.
///
/// A factory can't run before <c>AttachEngine</c> has the SoundFlow engine
/// and format — that constraint is why this is a list of delegates handed in
/// at composition (<see cref="DeckFactory"/>/<c>SholtoStackFactory</c>,
/// <c>BenchDeckFactory</c>) rather than a list of already-built modifiers.
///
/// Adding a fourth effect is one factory added to <see cref="Chain"/> —
/// no change to <see cref="Deck"/>, <see cref="IDeckMixer"/>, or
/// <see cref="DeckMixer"/> (whose <c>AttachModifiers</c> looks up the 3
/// effects it needs by type, ignoring anything else in the list).
/// </summary>
public sealed class DeckEffectFactory : IDeckEffectFactory
{
    /// <summary>Builds the chain, handing the shared <paramref name="tempoMath"/>
    /// to the tempo-synced effects (echo, beat-repeat) at their construction.</summary>
    public DeckEffectFactory(ITempoMath tempoMath, IOptions<TrimOptions>? trimOptions = null)
    {
        var trim = trimOptions?.Value ?? new TrimOptions();
        Chain =
        [
            (engine, format) => new BiquadEq3Band(engine, format, new EffectOutputStage(format)),
            (engine, format) => new DjFilter(engine, format, new EffectOutputStage(format)),
            (engine, format) => new EchoEffect(engine, format, tempoMath, new EffectOutputStage(format)),
            (engine, format) => new BeatRepeatEffect(engine, format, tempoMath, new EffectOutputStage(format)),
            (engine, format) => new CrushEffect(engine, format, new EffectOutputStage(format)),
            (engine, format) => new TransEffect(engine, format, new EffectOutputStage(format)),
        ];
        DeckChain =
        [
            (engine, format) => new TrimEffect(engine, format, new EffectOutputStage(format), trim),
            // Chain[1] is the COLOR filter: it goes last so it colours the Beat FX output as well as the dry deck
            // (a roll/echo/crush/trans engaged while the knob is turned still follows the knob).
            Chain[0], .. Chain.Skip(2), Chain[1],
        ];
    }

    /// <summary>Today's chain, in today's order — EQ, then the COLOR filter
    /// (post-EQ, matching the Pioneer channel-strip order), then the echo
    /// (post-filter), then beat-repeat, then crush, then trans. Shared by the real app
    /// (<c>SholtoStackFactory</c>) and Sholto.Interface.Bench (<c>BenchDeckFactory</c>)
    /// so both build the identical chain.</summary>
    public IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> Chain { get; }

    /// <summary>What a deck is built with: the TRIM gain first (ahead of the EQ), then the EQ, the Beat FX (echo, roll,
    /// crush, trans) and the COLOR filter LAST, so the filter and a Beat FX stack. Kept apart from <see cref="Chain"/>
    /// so the effects keep their positions there.</summary>
    public IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> DeckChain { get; }
}
