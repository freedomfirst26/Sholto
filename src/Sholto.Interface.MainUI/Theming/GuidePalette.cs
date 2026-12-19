using Avalonia.Media;

namespace Sholto.Interface.MainUI.Theming;

/// <summary>The first-run guide's colours: the ring and pointer round a target, and the dim over the rest of the
/// window (alpha included). From the theme's optional "guide" group, else <c>Themes/defaults.json</c>.</summary>
public sealed record GuidePalette(Color Pointer, Color Spotlight);
