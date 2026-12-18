namespace Sholto.App.Performance;

/// <summary>Where a deck's playhead is on its beat grid. <c>BeatInBar</c> runs 1..BeatsPerBar; <c>BeatFraction</c> is 0..1 through
/// the current beat. Not <c>Valid</c> when the deck has no grid or the playhead is outside it.</summary>
public readonly record struct BeatPosition(bool Valid, int BeatInBar, int BeatsPerBar, double BeatFraction);
