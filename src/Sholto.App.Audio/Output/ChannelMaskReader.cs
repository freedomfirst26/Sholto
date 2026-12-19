using NAudio.Wave;

namespace Sholto.App.Audio.Output;

/// <summary>NAudio keeps <c>dwChannelMask</c> private, so the format is serialized and the mask read back from its
/// wire layout: a 4-byte size prefix, the 18-byte WAVEFORMATEX, the 2-byte <c>wValidBitsPerSample</c>, then the mask.</summary>
public sealed class ChannelMaskReader : IChannelMaskReader
{
    /// <summary>Byte offset of <c>dwChannelMask</c> in NAudio's serialized WAVEFORMATEXTENSIBLE (a format fact).</summary>
    private const int MaskOffset = 24;

    public uint Read(WaveFormat format)
    {
        if (format.Encoding != WaveFormatEncoding.Extensible) return 0;
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
            format.Serialize(writer);
        var bytes = stream.ToArray();
        return bytes.Length < MaskOffset + sizeof(uint) ? 0 : BitConverter.ToUInt32(bytes, MaskOffset);
    }
}
