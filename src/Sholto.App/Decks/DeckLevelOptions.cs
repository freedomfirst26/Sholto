namespace Sholto.App.Decks;

/// <summary>How a deck's level meter is fed.</summary>
public sealed class DeckLevelOptions
{
    /// <summary>How many level updates a second.</summary>
    public double RateHz { get; set; } = 30.0;

    /// <summary>How fast a meter falls after a peak, in dB a second.</summary>
    public double FallDbPerSecond { get; set; } = 40.0;

    /// <summary>A change smaller than this (linear) is not published; below it the level is taken as silence.</summary>
    public double ChangeEpsilon { get; set; } = 0.002;
}
