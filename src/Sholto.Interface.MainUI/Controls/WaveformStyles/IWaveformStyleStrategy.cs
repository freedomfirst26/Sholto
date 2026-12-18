using Sholto.Interface.MainUI.Theming;
using SkiaSharp;
using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>One way of drawing a deck's waveform body (Rekordbox calls these styles: 3-BAND, RGB, …).
/// <see cref="WaveformControl"/> hands a track's peaks to the active strategy once per track, palette or
/// style change, on a background thread, and blits the returned image every frame; everything drawn live
/// on top (beatgrid, playhead, loop, vocal lane, markers) is the control's and is the same for every
/// style.</summary>
public interface IWaveformStyleStrategy
{
    /// <summary>Stable identifier, persisted as the user's choice. Never rename one: a saved id that no
    /// longer matches falls back to the default style.</summary>
    string Id { get; }

    /// <summary>The name the DJ sees (Rekordbox's: "3-BAND", "RGB").</summary>
    string DisplayName { get; }

    /// <summary>Render the whole track's waveform body into an offscreen image, one column per peak.
    /// Runs off the UI thread. Returns null when there is nothing to draw or <paramref name="ct"/> was
    /// cancelled.</summary>
    SKImage? Bake(WaveformPeaks peaks, WaveformPalette palette, CancellationToken ct);

    /// <summary>The bake a deck blits: like <see cref="Bake"/>, but tiled and at the style's own column rate,
    /// so a style with finer data than the peaks (RGB, from <see cref="WaveformPeaks.Detail"/>) can draw it.
    /// <paramref name="pixelHeight"/> is the deck's height in device pixels (0: the style's default), for a style that bakes at 1:1 vertically. A style with nothing finer wraps <see cref="Bake"/> in one tile.</summary>
    WaveformBake? BakeDeck(WaveformPeaks peaks, WaveformPalette palette, CancellationToken ct, int pixelHeight = 0);

    /// <summary>True when an image baked with <paramref name="baked"/> would look the same with
    /// <paramref name="next"/> — the palette colours this style bakes are unchanged — so a theme switch
    /// can skip the rebake.</summary>
    bool BakesSameColours(WaveformPalette baked, WaveformPalette next);
}
