namespace Sholto.App.Audio.Output;

/// <summary>Reads the speaker mask out of an NAudio wave format.</summary>
public interface IChannelMaskReader
{
    /// <summary>The format's <c>dwChannelMask</c> when it is WAVEFORMATEXTENSIBLE, otherwise 0.</summary>
    uint Read(NAudio.Wave.WaveFormat format);
}
