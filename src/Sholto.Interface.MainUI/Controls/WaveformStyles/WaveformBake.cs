using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>A baked deck waveform: the whole track cut into tiles of at most <see cref="TileWidth"/> columns
/// laid side by side (one baked image per 6-minute track would be 54,000 columns wide, past some GPU texture
/// limits). A column is whatever the style bakes at: a 150-a-second detail column for the 3-BAND and RGB styles. Owns its images.</summary>
public sealed class WaveformBake(SKImage[] tiles, int tileWidth, int totalColumns) : IDisposable
{
    public SKImage[] Tiles { get; } = tiles;

    /// <summary>Columns in every tile but the last.</summary>
    public int TileWidth { get; } = tileWidth;

    /// <summary>Columns across all tiles.</summary>
    public int TotalColumns { get; } = totalColumns;

    public int Height => Tiles.Length == 0 ? 0 : Tiles[0].Height;

    public void Dispose()
    {
        foreach (var tile in Tiles) tile.Dispose();
    }
}
