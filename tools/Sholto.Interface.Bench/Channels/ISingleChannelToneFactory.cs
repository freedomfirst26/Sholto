using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Channels;

public interface ISingleChannelToneFactory
{
    /// <summary>The channel-test tone (440 Hz at amplitude 0.25) on zero-based <paramref name="channelIndex"/> of <paramref name="format"/>.</summary>
    SoundComponent Create(SfEngine engine, AudioFormat format, int channelIndex);
}
