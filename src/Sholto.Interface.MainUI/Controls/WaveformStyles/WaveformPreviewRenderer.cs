using Avalonia.Media.Imaging;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;
using SkiaSharp;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Default <see cref="IWaveformPreviewRenderer"/>: bakes the whole track exactly as a deck would
/// (so the calibration matches what the decks show) and hands it back as one bitmap, a column per baked
/// column (the tiles joined side by side).</summary>
public sealed class WaveformPreviewRenderer : IWaveformPreviewRenderer
{
    public Bitmap? Render(IWaveformStyleStrategy style, WaveformPeaks peaks, WaveformPalette palette)
    {
        using var bake = style.BakeDeck(peaks, palette, CancellationToken.None);
        if (bake is null || bake.Tiles.Length == 0) return null;

        SKData data;
        if (bake.Tiles.Length == 1)
        {
            data = bake.Tiles[0].Encode(SKEncodedImageFormat.Png, 100);
        }
        else
        {
            var info = new SKImageInfo(bake.TotalColumns, bake.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(info);
            for (int t = 0; t < bake.Tiles.Length; t++)
                surface.Canvas.DrawImage(bake.Tiles[t], t * bake.TileWidth, 0);
            using var joined = surface.Snapshot();
            data = joined.Encode(SKEncodedImageFormat.Png, 100);
        }
        using var owned = data;
        using var stream = new MemoryStream(owned.ToArray());
        return new Bitmap(stream);
    }
}
