namespace Sholto.Interface.MainUI;

/// <summary>Deck view settings, supplied via the standard <c>IOptions&lt;DeckViewOptions&gt;</c> pipeline like
/// <see cref="FeatureOptions"/>. Defaults live here.</summary>
public sealed class DeckViewOptions
{
    /// <summary>Opacity of a stem chip whose level is turned fully down (0..1), so a quiet stem stays readable.
    /// A muted chip stays at 1 so its hollow look differs from a low level.</summary>
    public double StemChipMinOpacity { get; set; } = 0.3;

    /// <summary>Seconds the beat-effect length chip ("Echo 1/2") stays after the length last changed with no
    /// effect held, so the BEAT arrows still give feedback.</summary>
    public double BeatFxLabelLingerSeconds { get; set; } = 2.0;

    /// <summary>Debug: mark, on the deck waveform, every bar whose beats sit off the grid. Off by default; the
    /// startup reads it from the <c>debug_show_grid_fit</c> setting (see <c>SettingsKeys.DebugShowGridFit</c>).</summary>
    public bool ShowGridFit { get; set; }

    /// <summary>A bar is marked when the median distance of its detected beats from the grid is over this many milliseconds.</summary>
    public double GridFitMarkThresholdMs { get; set; } = 20;
}
