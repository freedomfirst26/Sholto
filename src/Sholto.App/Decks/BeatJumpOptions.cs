namespace Sholto.App.Decks;

/// <summary>How far the BEAT JUMP size can be shrunk or grown, supplied via the standard
/// <c>IOptions&lt;BeatJumpOptions&gt;</c> pipeline. The size is a scale on each pad's own beats: 1 jumps
/// the pad's beats as printed, 0.5 half as far, 2 twice as far.</summary>
public sealed class BeatJumpOptions
{
    /// <summary>The smallest scale halving reaches (1/8: the 4-bar pads jump half a bar).</summary>
    public double MinScale { get; set; } = 0.125;

    /// <summary>The largest scale doubling reaches (8: the 32-bar pads jump 256 bars).</summary>
    public double MaxScale { get; set; } = 8;
}
