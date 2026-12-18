using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Decks;
using Sholto.Data;

namespace Sholto.App.VocalClash;

/// <summary>See <see cref="IDeckVocalSnapshotReader"/>. A deck is audible when its vocal stem is on and at least the audible level, and its gain is at least the audible gain (unmeasured gain plays at unity).</summary>
public sealed class DeckVocalSnapshotReader(IOptions<VocalClashOptions> options) : IDeckVocalSnapshotReader
{
    // Loop bounds are interleaved stereo samples.
    private const double SamplesPerSecond = 2.0 * AudioFileDecoder.TargetSampleRate;

    private readonly VocalClashOptions _options = options.Value;

    public DeckVocalSnapshot Read(IDeckSession deck)
    {
        var loop = deck.Looping.ActiveLoop;
        double? loopStart = loop is { } l ? l.StartSample / SamplesPerSecond : null;
        double? loopEnd = loop is { } l2 ? l2.EndSample / SamplesPerSecond : null;
        var gain = deck.GainKnown ? deck.EffectiveGain : 1.0;
        var audible = deck.VocalsActive && deck.VocalsLevel >= _options.AudibleVocalLevel && gain >= _options.AudibleGain;
        return new DeckVocalSnapshot(
            deck.PlaybackSeconds, deck.Tempo.PlaybackSpeed, deck.LoadedTrack?.Duration.TotalSeconds ?? 0,
            loopStart, loopEnd, deck.Analysis.Get<IReadOnlyList<VocalRegion>>(), audible,
            deck.IsPlaying, deck.IsScrubbing || deck.IsScratching, deck.EffectiveBpm);
    }
}
