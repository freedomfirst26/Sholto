namespace Sholto.Data;

/// <summary>Where each deck is in its bar and the nudge needed to land on the nearest downbeat. <c>BeatInBar</c> runs 1..N;
/// 0 means no grid or outside the grid. <c>OffsetBeats</c> and <c>OffsetMs</c> are the shortest bar-phase move (within half a bar)
/// that puts <c>NudgedDeck</c> (1 or 2) on the other deck's downbeat: positive = nudge right (speed up or push forward), negative = left.
/// The sign is mirrored when the nudged deck is the right-hand one.
/// <c>Locked</c> is true while the magnet holds the decks: the meter shows green and the offset is the real residual.
/// <c>BothPlaying</c> is true while both decks are playing; the strip draws nothing otherwise (unless locked).
/// State.</summary>
public readonly record struct PhaseMeterFrame(
    int Deck1BeatInBar, int Deck1BeatsPerBar, int Deck2BeatInBar, int Deck2BeatsPerBar,
    bool HasOffset, double OffsetBeats, double OffsetMs, int NudgedDeck, bool Locked = false, bool BothPlaying = false) : IStateEvent
{
    public int Slot => 0;
}
