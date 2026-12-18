
using Microsoft.Extensions.Options;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>The recipe for the shipped styles: 3-BAND (default) then RGB. Both draw per-column strokes from the detail
/// waveform and share one band scaler and one detail calibrator; 3-BAND is Rekordbox's 3Band (bass blue, mids amber,
/// highs white), RGB the red/green/blue mix.</summary>
public sealed class WaveformStylesFactory(IOptions<WaveformStyleOptions> options) : IWaveformStylesFactory
{
    private readonly WaveformStyleOptions _options = options.Value;

    public IWaveformStyles Create()
    {
        IWaveformBandScaler scaler = new WaveformBandScaler();
        IWaveformBakeFactory bakes = new WaveformBakeFactory();
        IDetailBandCalibrator calibrator = new DetailBandCalibrator();
        return new WaveformStyles([
            new ThreeBandWaveformStrategy(scaler, calibrator, bakes, _options),
            new RgbWaveformStrategy(scaler, new RgbColourMixer(_options.RgbFloorShare), calibrator, bakes, _options),
        ], _options.EnabledStyles);
    }
}
