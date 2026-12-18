namespace Sholto.StemWorker.Dsp;

/// <summary>The fixed numbers of demucs 4.1.0's htdemucs, written once. Constants only.</summary>
public sealed class HtdemucsShape
{
    public const int SampleRate = 44100;
    public const int Channels = 2;
    public const int Sources = 4;

    /// <summary>The model's 7.8 s segment.</summary>
    public const int Segment = 343980;

    /// <summary><c>int(0.75 * Segment)</c>: a quarter overlap between neighbouring segments.</summary>
    public const int Stride = (int)(0.75 * Segment);

    /// <summary>The longest shift demucs draws, half a second; also the zero padding either side of the track.</summary>
    public const int MaxShift = SampleRate / 2;

    public const int NFft = 4096;
    public const int Hop = 1024;
    public const int Bins = 2048;
    public const int Frames = 336;

    /// <summary>The reflect padding before the transform: <c>hop / 2 * 3</c>.</summary>
    public const int Pad = Hop / 2 * 3;

    /// <summary>Spectrogram layout: <c>[channel * 2 + (0 = re, 1 = im)][bin][frame]</c>.</summary>
    public const int SpectrumChannels = Channels * 2;

    /// <summary>Samples of the padded signal the transform reads: <c>Segment + 2 * Pad + (Frames * Hop - Segment)</c>.</summary>
    public const int PaddedLength = Segment + 2 * Pad + (Frames * Hop - Segment);

    /// <summary>The order of the sources in the network's output.</summary>
    public const string SourceOrder = "drums,bass,other,vocals";
}
