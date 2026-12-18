using Sholto.Data;

namespace Sholto.App.VocalClash;

/// <summary>What the forecast needs of one deck at one frame. Loop bounds are in track seconds.</summary>
public readonly record struct DeckVocalSnapshot(
    double PositionSec, double Speed, double DurationSec,
    double? LoopStartSec, double? LoopEndSec,
    IReadOnlyList<VocalRegion>? Regions, bool Audible,
    bool Playing, bool Frozen, double Bpm);
