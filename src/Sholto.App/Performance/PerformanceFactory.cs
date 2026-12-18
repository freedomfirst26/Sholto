using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.App.Decks;
using Sholto.App.VocalClash;

namespace Sholto.App.Performance;

/// <summary>Builds the performance buckets: one <see cref="JogRecency"/> shared by the jog paths (writer)
/// and the scrub flag and magnet (reader).</summary>
public sealed class PerformanceFactory(ILogFactory logs, IEventPublisher publisher) : IPerformanceFactory
{
    private readonly ILogFactory _logs = logs;
    private readonly IEventPublisher _publisher = publisher;

    public PerformanceStack Build(IDecks decks, IPlaybackRequests playback,
        IOptions<ScratchOptions> scratchOptions, IOptions<MagnetismOptions> magnetismOptions, IOptions<VocalClashOptions> vocalClashOptions, IFrameClock clock)
    {
        var recency = new JogRecency(clock, scratchOptions);
        var seek = new JogSeek(decks, recency);
        var scratch = new ScratchEngine(decks, playback, recency, clock, scratchOptions, _logs.Create("scratch"));
        var positions = new BeatPositionReader();
        var barPhase = new BarPhaseError();
        var magnet = new MagnetSnap(decks, recency, positions, clock, magnetismOptions, _logs.Create("Magnet"), barPhase);
        var platter = new Platter(decks, scratch, seek, recency, scratchOptions);
        var tick = new PerformanceTick(clock, decks, magnet, seek, scratch);
        var phaseMeter = new PhaseMeter(clock, decks, positions, recency, _publisher, barPhase, magnet);
        var vocalClash = new VocalClashMonitor(clock, decks, new DeckVocalSnapshotReader(vocalClashOptions),
            new VocalClashForecaster(vocalClashOptions), _publisher, vocalClashOptions);
        return new PerformanceStack(platter, scratch, magnet, tick, phaseMeter, vocalClash);
    }
}
