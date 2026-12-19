namespace Sholto.Interface.Bench.Channels;

/// <summary>
/// Writes a sine tone onto one channel of an interleaved buffer and silence onto every other channel.
/// The phase carries across calls, so consecutive device buffers join without a click.
/// </summary>
/// <param name="channelIndex">Zero-based output channel that carries the tone.</param>
/// <param name="frequencyHz">Tone frequency.</param>
/// <param name="sampleRate">Frames per second of the buffers written.</param>
/// <param name="amplitude">Peak level of the tone, full scale 1.</param>
public sealed class ToneFrameWriter(int channelIndex, double frequencyHz, int sampleRate, float amplitude)
{
    private readonly int _channelIndex = channelIndex;
    private readonly double _step = 2 * Math.PI * frequencyHz / sampleRate;
    private readonly float _amplitude = amplitude;
    private double _phase;

    /// <summary>Fills <paramref name="interleaved"/> (whole frames of <paramref name="channels"/> samples).</summary>
    public void Write(Span<float> interleaved, int channels)
    {
        interleaved.Clear();
        int frames = interleaved.Length / channels;
        bool audible = _channelIndex >= 0 && _channelIndex < channels;
        for (int frame = 0; frame < frames; frame++)
        {
            if (audible) interleaved[frame * channels + _channelIndex] = _amplitude * (float)Math.Sin(_phase);
            _phase += _step;
            if (_phase >= 2 * Math.PI) _phase -= 2 * Math.PI;
        }
    }
}
