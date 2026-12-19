using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Channels;

/// <summary>Builds the channel-test tone: an A (440 Hz) at a quarter of full scale, loud enough to hear and far from clipping.</summary>
public sealed class SingleChannelToneFactory : ISingleChannelToneFactory
{
    private const double FrequencyHz = 440;
    private const float Amplitude = 0.25f;

    public SoundComponent Create(SfEngine engine, AudioFormat format, int channelIndex) =>
        new SingleChannelTone(engine, format, new ToneFrameWriter(channelIndex, FrequencyHz, format.SampleRate, Amplitude));
}
