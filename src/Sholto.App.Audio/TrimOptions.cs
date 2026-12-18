namespace Sholto.App.Audio;

/// <summary>The TRIM knob's range. The knob's centre is unity; below it the gain falls linearly to silence at the bottom
/// (minus infinity dB), above it the gain rises to <see cref="MaxDb"/>, as on Rekordbox.</summary>
public sealed class TrimOptions
{
    /// <summary>Boost at the top of the knob, in dB.</summary>
    public double MaxDb { get; set; } = 12.0;
}
