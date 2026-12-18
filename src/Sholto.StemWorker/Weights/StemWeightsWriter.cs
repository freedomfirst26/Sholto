using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;

namespace Sholto.StemWorker.Weights;

public sealed class StemWeightsWriter : IStemWeightsWriter
{
    public void Write(string checkpointPath, StemManifest manifest, string destination)
    {
        var temp = destination + ".part";
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        try
        {
            using var zip = ZipFile.OpenRead(checkpointPath);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            long written = 0;
            using (var output = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16))
            {
                foreach (var tensor in manifest.Tensors.OrderBy(t => t.WeightsOffset))
                {
                    if (tensor.WeightsOffset != written)
                        throw new InvalidDataException($"The manifest's tensors are not contiguous at {tensor.Name}.");
                    var entry = zip.GetEntry(tensor.Storage)
                        ?? throw new InvalidDataException($"The checkpoint has no entry {tensor.Storage} for {tensor.Name}.");
                    using var source = entry.Open();
                    Skip(source, tensor.StorageOffsetElems * 2);
                    var half = new byte[tensor.Numel * 2];
                    source.ReadExactly(half);
                    var floats = new byte[tensor.Numel * 4];
                    for (long i = 0; i < tensor.Numel; i++)
                    {
                        var value = (float)BitConverter.UInt16BitsToHalf(BinaryPrimitives.ReadUInt16LittleEndian(half.AsSpan((int)(i * 2))));
                        BinaryPrimitives.WriteSingleLittleEndian(floats.AsSpan((int)(i * 4)), value);
                    }
                    output.Write(floats);
                    hash.AppendData(floats);
                    written += floats.Length;
                }
            }
            if (manifest.WeightsBytes > 0 && written != manifest.WeightsBytes)
                throw new InvalidDataException($"The weights file has {written} bytes, expected {manifest.WeightsBytes}.");
            var actual = Convert.ToHexString(hash.GetHashAndReset());
            if (!string.IsNullOrEmpty(manifest.WeightsSha256) && !actual.Equals(manifest.WeightsSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"The converted weights do not match the manifest (SHA-256 {actual}, expected {manifest.WeightsSha256}).");
            File.Move(temp, destination, overwrite: true);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or EndOfStreamException)
        {
            throw new StemModelUnavailableException($"The stem model could not be converted: {ex.Message}", ex);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private void Skip(Stream source, long bytes)
    {
        var scratch = new byte[1 << 16];
        while (bytes > 0)
        {
            int n = source.Read(scratch, 0, (int)Math.Min(scratch.Length, bytes));
            if (n == 0) throw new EndOfStreamException();
            bytes -= n;
        }
    }
}
