using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>See <see cref="IBeatPositionReader"/>. Allocates nothing.</summary>
public sealed class BeatPositionReader : IBeatPositionReader
{
    private const int DefaultBeatsPerBar = 4;
    private const int MaxBeatsPerBar = 8;
    private const double DownbeatMatchSec = 0.005;

    public BeatPosition Read(IDeckSession deck)
    {
        var basic = deck.Analysis.Basic;
        if (basic is null) return default;
        var beats = basic.BeatTimes;
        var downbeats = basic.DownbeatTimes;
        if (beats.Length < 2 || downbeats.Length == 0) return default;

        double pos = deck.PlaybackSeconds;
        if (pos < beats[0] || pos >= beats[^1]) return default;

        int i = LastAtOrBefore(beats, pos);
        if (i < 0 || i >= beats.Length - 1) return default;
        double span = beats[i + 1] - beats[i];
        if (span <= 0) return default;
        double fraction = (pos - beats[i]) / span;

        // The last downbeat at or before the playhead; before the first one, count back from the first.
        int d = Math.Max(LastAtOrBefore(downbeats, pos), 0);
        int j = IndexOfBeat(beats, downbeats[d]);
        if (j < 0) return default;

        var grid = deck.SectionGrid;
        int perBar = grid.IsEmpty ? DefaultBeatsPerBar : Math.Clamp(grid.BeatsPerBar, 1, MaxBeatsPerBar);
        int inBar = (((i - j) % perBar) + perBar) % perBar + 1;
        return new BeatPosition(true, inBar, perBar, fraction);
    }

    /// <summary>The index of the last element at or before <paramref name="t"/>, or -1 when all are after it.</summary>
    private int LastAtOrBefore(double[] sorted, double t)
    {
        int idx = Array.BinarySearch(sorted, t);
        return idx >= 0 ? idx : ~idx - 1;
    }

    /// <summary>The beat index a downbeat sits on: an exact hit, else the nearest within 5 ms, else -1.</summary>
    private int IndexOfBeat(double[] beats, double t)
    {
        int idx = Array.BinarySearch(beats, t);
        if (idx >= 0) return idx;
        int next = ~idx;
        int best = -1;
        double bestGap = DownbeatMatchSec;
        if (next < beats.Length && beats[next] - t <= bestGap) { best = next; bestGap = beats[next] - t; }
        if (next - 1 >= 0 && t - beats[next - 1] <= bestGap) best = next - 1;
        return best;
    }
}
