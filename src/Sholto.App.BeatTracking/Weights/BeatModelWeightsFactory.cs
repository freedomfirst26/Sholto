// Independent C# implementation of the Beat This! beat and downbeat network
// (Foscarin, Schluter and Widmer, "Beat This! Accurate beat tracking without DBN postprocessing", ISMIR 2024;
// https://github.com/CPJKU/beat_this). It loads the MIT-licensed Beat This! "final0" weights, converted to
// the Sholto .sbm file format. The architecture follows the published paper; no Beat This! source code is
// copied. Beat This! is Copyright (c) 2024 Institute of Computational Perception, JKU Linz, MIT licence.
// See THIRD-PARTY-NOTICES.md for the full notice.

using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Weights;

/// <summary>Reads the Sholto .sbm weight file (the converted Beat This! "final0" weights) into packed layers.</summary>
public sealed class BeatModelWeightsFactory(IPackedLinearFactory packer) : IBeatModelWeightsFactory
{
    private const int Version = 1;
    private const int Alignment = 64;
    private const float BatchNormEpsilon = 1e-5f;

    private readonly IPackedLinearFactory _packer = packer;

    public BeatModelWeights Create(byte[] file, string expectedSha256)
    {
        if (!string.IsNullOrEmpty(expectedSha256))
        {
            string actual = Convert.ToHexString(SHA256.HashData(file));
            if (!actual.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"The beat model file is not the expected one (SHA-256 {actual}, expected {expectedSha256}).");
        }
        var tensors = ReadIndex(file, out int dataStart);
        var reader = new TensorReader(file, dataStart, tensors);

        var stem = new StemWeights(
            Norm(reader, "frontend.stem.bn1d", 128),
            reader.Get("frontend.stem.conv2d.weight", 32, 1, 4, 3).ToArray(),
            Norm(reader, "frontend.stem.bn2d", 32));

        var blocks = new FrontendBlockWeights[3];
        int channels = 32;
        for (int b = 0; b < 3; b++, channels *= 2)
        {
            string p = $"frontend.blocks.{b}";
            blocks[b] = new FrontendBlockWeights(
                channels,
                Attention(reader, p + ".partial.attnF", channels), FeedForward(reader, p + ".partial.ffF", channels),
                Attention(reader, p + ".partial.attnT", channels), FeedForward(reader, p + ".partial.ffT", channels),
                Conv(reader, p + ".conv2d.weight", channels),
                Norm(reader, p + ".norm", channels * 2));
        }

        var projection = _packer.Create(reader.Get("frontend.linear.weight", 512, 1024), 512, 1024, reader.Get("frontend.linear.bias", 512));
        var attention = new AttentionWeights[6];
        var feedForward = new FeedForwardWeights[6];
        for (int l = 0; l < 6; l++)
        {
            attention[l] = Attention(reader, $"transformer_blocks.layers.{l}.0", 512);
            feedForward[l] = FeedForward(reader, $"transformer_blocks.layers.{l}.1", 512);
        }
        var head = _packer.Create(reader.Get("task_heads.beat_downbeat_lin.weight", 2, 512), 2, 512, reader.Get("task_heads.beat_downbeat_lin.bias", 2));
        return new BeatModelWeights(
            stem, blocks, projection, attention, feedForward,
            reader.Get("transformer_blocks.norm.gamma", 512).ToArray(), head,
            reader.Get("transformer_blocks.layers.0.0.rotary_embed.freqs", 16).ToArray());
    }

    private AttentionWeights Attention(TensorReader r, string p, int dim)
    {
        int heads = dim / 32;
        return new AttentionWeights(
            r.Get(p + ".norm.gamma", dim).ToArray(),
            _packer.Create(r.Get(p + ".to_qkv.weight", 3 * dim, dim), 3 * dim, dim, default),
            _packer.Create(r.Get(p + ".to_gates.weight", heads, dim), heads, dim, r.Get(p + ".to_gates.bias", heads)),
            _packer.Create(r.Get(p + ".to_out.0.weight", dim, dim), dim, dim, default));
    }

    private FeedForwardWeights FeedForward(TensorReader r, string p, int dim) => new(
        r.Get(p + ".net.0.gamma", dim).ToArray(),
        _packer.Create(r.Get(p + ".net.1.weight", 4 * dim, dim), 4 * dim, dim, r.Get(p + ".net.1.bias", 4 * dim)),
        _packer.Create(r.Get(p + ".net.4.weight", dim, 4 * dim), dim, 4 * dim, r.Get(p + ".net.4.bias", dim)));

    /// <summary>The [2c, c, 2, 3] convolution as six [2c, c] matrices, indexed freqTap * 3 + timeTap.</summary>
    private PackedLinear[] Conv(TensorReader r, string name, int c)
    {
        var w = r.Get(name, 2 * c, c, 2, 3);
        var result = new PackedLinear[6];
        var sub = new float[2 * c * c];
        for (int df = 0; df < 2; df++)
        {
            for (int kt = 0; kt < 3; kt++)
            {
                for (int o = 0; o < 2 * c; o++)
                    for (int i = 0; i < c; i++)
                        sub[o * c + i] = w[((o * c + i) * 2 + df) * 3 + kt];
                result[df * 3 + kt] = _packer.Create(sub, 2 * c, c, default);
            }
        }
        return result;
    }

    private ChannelAffine Norm(TensorReader r, string p, int n)
    {
        var g = r.Get(p + ".weight", n);
        var b = r.Get(p + ".bias", n);
        var m = r.Get(p + ".running_mean", n);
        var v = r.Get(p + ".running_var", n);
        var scale = new float[n];
        var shift = new float[n];
        for (int i = 0; i < n; i++)
        {
            scale[i] = g[i] / MathF.Sqrt(v[i] + BatchNormEpsilon);
            shift[i] = b[i] - m[i] * scale[i];
        }
        return new ChannelAffine(scale, shift);
    }

    private Dictionary<string, (int[] Shape, long Offset)> ReadIndex(byte[] file, out int dataStart)
    {
        if (file.Length < 12 || Encoding.ASCII.GetString(file, 0, 4) != "SHBM")
            throw new InvalidDataException("Not a Sholto beat model file (missing the SHBM header).");
        int version = BitConverter.ToInt32(file, 4);
        if (version != Version) throw new InvalidDataException($"Unsupported beat model file version {version} (expected {Version}).");
        int headerLength = BitConverter.ToInt32(file, 8);
        if (headerLength <= 0 || 12L + headerLength > file.Length) throw new InvalidDataException("The beat model file header is truncated.");
        dataStart = (12 + headerLength + Alignment - 1) / Alignment * Alignment;

        var index = new Dictionary<string, (int[], long)>();
        using var doc = JsonDocument.Parse(file.AsMemory(12, headerLength));
        foreach (var t in doc.RootElement.GetProperty("tensors").EnumerateArray())
            index[t.GetProperty("name").GetString()!] =
                (t.GetProperty("shape").EnumerateArray().Select(d => d.GetInt32()).ToArray(), t.GetProperty("offset").GetInt64());
        return index;
    }

    /// <summary>Looks tensors up by name, checking the shape and that the data lies inside the file.</summary>
    private sealed class TensorReader(byte[] file, int dataStart, Dictionary<string, (int[] Shape, long Offset)> index)
    {
        private readonly byte[] _file = file;
        private readonly int _dataStart = dataStart;
        private readonly Dictionary<string, (int[] Shape, long Offset)> _index = index;

        public ReadOnlySpan<float> Get(string name, params int[] shape)
        {
            if (!_index.TryGetValue(name, out var entry)) throw new InvalidDataException($"The beat model file has no tensor '{name}'.");
            if (!entry.Shape.AsSpan().SequenceEqual(shape))
                throw new InvalidDataException($"Tensor '{name}' has shape [{string.Join(",", entry.Shape)}], expected [{string.Join(",", shape)}].");
            long count = shape.Aggregate(1L, (a, b) => a * b);
            long start = _dataStart + entry.Offset * 4;
            if (start + count * 4 > _file.Length) throw new InvalidDataException($"Tensor '{name}' runs past the end of the file.");
            return MemoryMarshal.Cast<byte, float>(_file.AsSpan((int)start, (int)(count * 4)));
        }
    }
}
