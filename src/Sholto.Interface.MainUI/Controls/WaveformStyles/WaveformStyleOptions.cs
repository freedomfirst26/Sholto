namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Waveform style look, supplied via the standard <c>IOptions&lt;WaveformStyleOptions&gt;</c> pipeline like
/// <see cref="Sholto.Interface.MainUI.FeatureOptions"/>. Defaults live here.</summary>
public sealed class WaveformStyleOptions
{
    /// <summary>Ids of the waveform styles the DJ may choose. Every other style stays listed in the Layout Wizard but
    /// greyed out, and a saved choice outside this list loads as the default. For now only the 3-BAND
    /// waveform's 3-BAND; add "rgb" here to bring RGB back.</summary>
    public string[] EnabledStyles { get; set; } = ["three-band"];

    /// <summary>RGB style (peaks fallback): share of the weakest band subtracted before mixing colours (1 = winner takes all,
    /// 0 = plain weights).</summary>
    public float RgbFloorShare { get; set; } = 0.75f;

    /// <summary>RGB style (peaks fallback): columns either side averaged into each column's colour. 0 keeps every
    /// column's own colour, so a kick is not washed into its neighbours.</summary>
    public int RgbColourRadius { get; set; } = 0;

    /// <summary>RGB style, detail bake: how much of the mid band counts toward a column's height (Rekordbox's
    /// beat-link weights are low 0.4, mid 0.3, high 0.06; here relative to the low band's 1).</summary>
    public float RgbMidHeightWeight { get; set; } = 0.6f;

    /// <summary>RGB style, detail bake: how much of the high band counts toward a column's height.</summary>
    public float RgbHighHeightWeight { get; set; } = 0.4f;

    /// <summary>RGB style, detail bake: each band is divided by this percentile (0..1) of its level over the track,
    /// so a single spike does not flatten the rest.</summary>
    public float RgbCalibrationPercentile { get; set; } = 0.99f;

    /// <summary>RGB style, detail bake: scale applied to the mid and high levels before they are squared into the
    /// colour mix, so the low band leads where the bands are level.</summary>
    public float RgbMidHighColourScale { get; set; } = 0.8f;

    /// <summary>3-BAND style: height of the bass bar, as a share of the half-height at the bass reference level.</summary>
    public float ThreeBandLowHeightWeight { get; set; } = 1.0f;

    /// <summary>3-BAND style: height of the mid bar relative to the bass bar (the detail bytes are normalised per band, so this is by eye).</summary>
    public float ThreeBandMidHeightWeight { get; set; } = 0.55f;

    /// <summary>3-BAND style: height of the high bar relative to the bass bar.</summary>
    public float ThreeBandHighHeightWeight { get; set; } = 0.35f;

    /// <summary>3-BAND style: how much of the high colour is laid over the bass/mid bars where the highs overlap them (0..1).</summary>
    public float ThreeBandHighOverlayAlpha { get; set; } = 0.8f;

    /// <summary>3-BAND style: each band is divided by this percentile (0..1) of its level over the track.</summary>
    public float ThreeBandCalibrationPercentile { get; set; } = 0.99f;

    /// <summary>Deck waveform: device pixels one detail column is drawn across. 1 draws one column per screen pixel, like
    /// Rekordbox, so a kick is a solid block with a hard front; 2 zooms in twice as far.</summary>
    public float DeckDevicePixelsPerDetailColumn { get; set; } = 1.0f;

    /// <summary>Deck waveform: above this many bake columns per device pixel the blit averages them (mipmaps) instead of
    /// sampling the nearest, so a thin front is not skipped. At or below it the blit is nearest, with hard edges.</summary>
    public float DeckMinifyAboveColumnsPerDevicePixel { get; set; } = 1.5f;
}
