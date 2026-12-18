namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Picks the calibration level of one detail band: the byte value a column must reach to fill the deck.</summary>
public interface IDetailBandCalibrator
{
    /// <summary>The given percentile (0..1) of the band's column bytes, at least 1.</summary>
    float Reference(byte[] band, float percentile);
}
