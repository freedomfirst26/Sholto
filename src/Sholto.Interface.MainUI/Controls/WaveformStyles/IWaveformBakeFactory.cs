using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Builds <see cref="WaveformBake"/>s from baked images.</summary>
public interface IWaveformBakeFactory
{
    /// <summary>A one-tile bake of <paramref name="image"/> (which it takes over), or null for null.</summary>
    WaveformBake? Single(SKImage? image);
}
