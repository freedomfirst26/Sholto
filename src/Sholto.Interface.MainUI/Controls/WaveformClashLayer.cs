using Sholto.Data;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>What the clash painter draws on one deck's waveform: the spans (this deck's track seconds), whether both audible vocals overlap right now, the theme colour, and a clock in seconds for the pulse.</summary>
internal readonly record struct WaveformClashLayer(VocalClashSpan[]? Spans, bool Now, SKColor Colour, double PulseSec);
