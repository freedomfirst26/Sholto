using System.IO.Compression;
using System.Security.Cryptography;
using Sholto.StemWorker.Weights;

namespace Sholto.StemWorker.Tests;

public sealed class StemWeightsWriterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("stem-weights").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Checkpoint(params Half[][] tensors)
    {
        var path = Path.Combine(_folder, "model.th");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        for (int i = 0; i < tensors.Length; i++)
        {
            using var s = zip.CreateEntry($"archive/data/{i}", CompressionLevel.NoCompression).Open();
            foreach (var h in tensors[i]) s.Write(BitConverter.GetBytes(h));
        }
        return path;
    }

    private StemManifest Manifest(string sha, long bytes) => new("url", "", 0, bytes, sha, "",
    [
        new StemManifestTensor("m.a", "a", [3], 3, 0, 12, "archive/data/0", 0),
        new StemManifestTensor("m.b", "b", [2], 2, 12, 8, "archive/data/1", 1),
    ]);

    [Fact]
    public void Each_tensor_is_widened_from_fp16_at_its_offset_and_the_checksum_is_checked()
    {
        var checkpoint = Checkpoint([(Half)1.5f, (Half)(-2f), (Half)0.25f], [(Half)9f, (Half)3.5f, (Half)(-1f)]);
        var expected = new float[] { 1.5f, -2f, 0.25f, 3.5f, -1f };
        var bytes = new byte[expected.Length * 4];
        Buffer.BlockCopy(expected, 0, bytes, 0, bytes.Length);
        var sha = Convert.ToHexString(SHA256.HashData(bytes));
        var destination = Path.Combine(_folder, "out", "w.weights");

        new StemWeightsWriter().Write(checkpoint, Manifest(sha, bytes.Length), destination);

        Assert.Equal(bytes, File.ReadAllBytes(destination));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(destination)!, "*.part"));
    }

    [Fact]
    public void A_checksum_that_does_not_match_leaves_no_file_and_reports_the_model_unavailable()
    {
        var checkpoint = Checkpoint([(Half)1f, (Half)2f, (Half)3f], [(Half)4f, (Half)5f]);
        var destination = Path.Combine(_folder, "w.weights");

        Assert.Throws<StemModelUnavailableException>(() =>
            new StemWeightsWriter().Write(checkpoint, Manifest(new string('0', 64), 20), destination));

        Assert.False(File.Exists(destination));
        Assert.False(File.Exists(destination + ".part"));
    }

    [Fact]
    public void A_missing_checkpoint_entry_reports_the_model_unavailable()
    {
        var checkpoint = Checkpoint([(Half)1f, (Half)2f, (Half)3f]);

        Assert.Throws<StemModelUnavailableException>(() =>
            new StemWeightsWriter().Write(checkpoint, Manifest("", 20), Path.Combine(_folder, "w.weights")));
    }

    [Fact]
    public void The_shipped_manifest_describes_533_contiguous_tensors()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "models", "htdemucs_manifest.json");

        var manifest = new StemManifestFactory().Create(File.ReadAllText(path));

        Assert.Equal(533, manifest.Tensors.Count);
        long at = 0;
        foreach (var t in manifest.Tensors.OrderBy(t => t.WeightsOffset))
        {
            Assert.Equal(at, t.WeightsOffset);
            at += t.Length;
        }
        Assert.Equal(manifest.WeightsBytes, at);
        Assert.Equal(84_141_911, manifest.SourceBytes);
    }
}
