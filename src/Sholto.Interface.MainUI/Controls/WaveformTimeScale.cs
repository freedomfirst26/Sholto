using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Track seconds to the waveform's screen x, by the same mapping the beat grid and the pointer handler use:
/// <c>x = (beatCol - centerPeak) / speed + width / 2</c>, the playhead being at the middle.</summary>
internal sealed class WaveformTimeScale
{
    /// <param name="peaksPerPixel">Grid peaks one logical pixel shows (the deck's zoom times its tempo).</param>
    public bool TryScreenX(double seconds, double width, double playPosition, double peaksPerPixel,
        WaveformPeaks? gridPeaks, WaveformPeaks? peaks, out double x)
    {
        x = 0;
        var reference = gridPeaks is { Min.Length: > 0 } ? gridPeaks : peaks is { Min.Length: > 0 } ? peaks : null;
        if (reference is null || reference.SecondsPerPeak <= 0) return false;
        var speed = peaksPerPixel > 0.001 ? peaksPerPixel : 1.0;
        var centerPeak = playPosition * reference.Min.Length;
        x = (seconds / reference.SecondsPerPeak - centerPeak) / speed + width / 2.0;
        return true;
    }
}
