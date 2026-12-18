using Avalonia.Media;

namespace Sholto.Interface.MainUI.Theming;

/// <summary>Tag editor chip and track-list tag indicator colours, and the chip colours of a genre read from the song files.</summary>
public sealed record TagPalette(Color ChipBg, Color ChipFg, Color IndicatorBg, Color IndicatorFg, Color GenreChipBg, Color GenreChipFg);
