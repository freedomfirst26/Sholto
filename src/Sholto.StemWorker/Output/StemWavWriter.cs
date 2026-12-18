using System.Buffers.Binary;
using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Output;

/// <summary>demucs's <c>save_audio</c> defaults: clip mode "rescale" (<c>y / max(1.01 * max|y|, 1)</c>), clamp to [-1, 1], then
/// 16-bit with the float scaled by 32767 and truncated toward zero. 44.1 kHz, interleaved.</summary>
public sealed class StemWavWriter : IStemWavWriter
{
    private readonly string[] _names = HtdemucsShape.SourceOrder.Split(',');

    public IReadOnlyList<string> Write(SeparatedStems stems, string directory, string fileNameTemplate)
    {
        Directory.CreateDirectory(directory);
        var paths = new List<string>();
        for (int s = 0; s < HtdemucsShape.Sources; s++)
        {
            var path = Path.Combine(directory, fileNameTemplate.Replace("{stem}", _names[s]).Replace("{ext}", "wav"));
            WriteStem(path, stems.Channels[s * 2], stems.Channels[s * 2 + 1], stems.Length);
            paths.Add(path);
        }
        return paths;
    }

    private void WriteStem(string path, float[] left, float[] right, int length)
    {
        float peak = 0;
        for (int i = 0; i < length; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
        float divisor = Math.Max(1.01f * peak, 1f);
        long dataBytes = (long)length * 4;
        var temp = path + ".part";
        using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
        {
            var header = new byte[44];
            "RIFF"u8.CopyTo(header);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(4), (int)(36 + dataBytes));
            "WAVEfmt "u8.CopyTo(header.AsSpan(8));
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(16), 16);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(20), 1);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(22), 2);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(24), HtdemucsShape.SampleRate);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(28), HtdemucsShape.SampleRate * 4);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(32), 4);
            BinaryPrimitives.WriteInt16LittleEndian(header.AsSpan(34), 16);
            "data"u8.CopyTo(header.AsSpan(36));
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(40), (int)dataBytes);
            file.Write(header);

            var block = new byte[(1 << 14) * 4];
            for (int offset = 0; offset < length; offset += 1 << 14)
            {
                int n = Math.Min(1 << 14, length - offset);
                for (int i = 0; i < n; i++)
                {
                    BinaryPrimitives.WriteInt16LittleEndian(block.AsSpan(i * 4), Quantise(left[offset + i], divisor));
                    BinaryPrimitives.WriteInt16LittleEndian(block.AsSpan(i * 4 + 2), Quantise(right[offset + i], divisor));
                }
                file.Write(block, 0, n * 4);
            }
        }
        File.Move(temp, path, overwrite: true);
    }

    private short Quantise(float value, float divisor) => (short)(Math.Clamp(value / divisor, -1f, 1f) * 32767f);
}
