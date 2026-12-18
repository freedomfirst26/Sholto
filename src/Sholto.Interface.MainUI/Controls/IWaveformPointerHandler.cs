using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls;

internal interface IWaveformPointerHandler
{
    /// <summary>The track time under screen x, using the transform the overlays draw with.
    /// False when neither peaks set has columns.</summary>
    /// <param name="peaksPerPixel">Grid peaks one logical pixel shows (the deck's zoom times its tempo).</param>
    bool TryAnchorSeconds(double x, double width, double playPosition, double peaksPerPixel,
        WaveformPeaks? gridPeaks, WaveformPeaks? peaks, out double seconds);
}
