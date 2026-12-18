using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Wraps a single baked image as a one-tile <see cref="WaveformBake"/>.</summary>
public sealed class WaveformBakeFactory : IWaveformBakeFactory
{
    public WaveformBake? Single(SKImage? image) =>
        image is null ? null : new WaveformBake([image], image.Width, image.Width);
}
