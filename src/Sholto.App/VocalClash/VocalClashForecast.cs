using Sholto.Data;

namespace Sholto.App.VocalClash;

/// <summary>The forecaster's result. One instance is reused by every call: read it before calling again.</summary>
public sealed class VocalClashForecast
{
    public const int MaxSpans = 64;

    public VocalClashState State { get; set; }

    /// <summary>Real seconds until the first clash starts, 0 when it already has. Meaningful for Potential, Ahead, Soon, Now.</summary>
    public double StartSec { get; set; }

    /// <summary>Real seconds the first clash lasts from its start, or from now when it is under way.</summary>
    public double LengthSec { get; set; }

    public int BarsToClash { get; set; }

    public int BeatsToClash { get; set; }

    public int ClashBars { get; set; }

    /// <summary>1 or 2 for a deck without a vocal map, else 0.</summary>
    public int UnknownDeck { get; set; }

    /// <summary>The clashes in deck 1's own track seconds. Unclipped at the horizon.</summary>
    public ClashSpanBuffer Deck1 { get; } = new(MaxSpans);

    /// <summary>The clashes in deck 2's own track seconds.</summary>
    public ClashSpanBuffer Deck2 { get; } = new(MaxSpans);

    /// <summary>True when both vocals are audible, so the spans are live rather than potential.</summary>
    public bool Live { get; set; }

    public void Reset(VocalClashState state)
    {
        State = state;
        StartSec = 0;
        LengthSec = 0;
        BarsToClash = 0;
        BeatsToClash = 0;
        ClashBars = 0;
        UnknownDeck = 0;
        Live = false;
        Deck1.Clear();
        Deck2.Clear();
    }
}
