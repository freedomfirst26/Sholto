namespace Sholto.Data;

/// <summary>One stretch of a deck's own track, in track seconds, where its vocal will overlap the other deck's. Live is false when one side's vocal is silenced (a potential clash).</summary>
public readonly record struct VocalClashSpan(double StartSec, double EndSec, bool Live);
