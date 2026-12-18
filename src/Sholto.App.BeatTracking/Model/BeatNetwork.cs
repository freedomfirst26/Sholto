// Independent C# implementation of the Beat This! beat and downbeat network
// (Foscarin, Schluter and Widmer, "Beat This! Accurate beat tracking without DBN postprocessing", ISMIR 2024;
// https://github.com/CPJKU/beat_this). It loads the MIT-licensed Beat This! "final0" weights, converted to
// the Sholto .sbm file format. The architecture follows the published paper; no Beat This! source code is
// copied. Beat This! is Copyright (c) 2024 Institute of Computational Perception, JKU Linz, MIT licence.
// See THIRD-PARTY-NOTICES.md for the full notice.

using Sholto.App.BeatTracking.Kernels;

namespace Sholto.App.BeatTracking.Model;

/// <summary>The network: stem, three front-end blocks, a linear projection, six rotary transformer blocks, and a
/// two-output head. Weights are shared and read-only, so concurrent windows are safe.</summary>
public sealed class BeatNetwork : IBeatNetwork
{
    public const int Mels = 128;
    private const int Dim = 512;
    private const int StemBins = 32;

    private readonly BeatModelWeights _weights;
    private readonly FrontendBlock[] _blocks;
    private readonly PartialAttention[] _attention;
    private readonly FeedForward[] _feedForward;
    private readonly IGemm _gemm;
    private readonly IVectorMath _math;
    private readonly ActivationArena _arena = new();

    public BeatNetwork(BeatModelWeights weights, FrontendBlock[] blocks, PartialAttention[] attention,
        FeedForward[] feedForward, IGemm gemm, IVectorMath math, int maxFrames)
    {
        _weights = weights;
        _blocks = blocks;
        _attention = attention;
        _feedForward = feedForward;
        _gemm = gemm;
        _math = math;
        MaxFrames = maxFrames;
    }

    public int MaxFrames { get; }

    public void TrimMemory() => _arena.Clear();

    public BeatLogits Forward(float[] spectrogram, int frames, ParallelOptions options)
    {
        if (frames > MaxFrames) throw new ArgumentOutOfRangeException(nameof(frames), "Window is longer than the network accepts.");
        var stem = _weights.Stem;

        // BatchNorm over mel bins, into [bin][frame].
        var input = _arena.Rent((long)Mels * frames);
        var melScale = stem.MelNorm.Scale;
        var melShift = stem.MelNorm.Shift;
        for (int t = 0; t < frames; t++)
            for (int f = 0; f < Mels; f++)
                input[f * frames + t] = spectrogram[t * Mels + f] * melScale[f] + melShift[f];

        // Stem conv (4 x 3, stride (4, 1), pad (0, 1)) to [32 bins][frame][32 channels].
        var x = _arena.Rent((long)StemBins * frames * 32);
        Parallel.For(0, StemBins, options, outBin =>
        {
            for (int t = 0; t < frames; t++)
            {
                for (int c = 0; c < 32; c++)
                {
                    float acc = 0;
                    for (int df = 0; df < 4; df++)
                    {
                        for (int kt = 0; kt < 3; kt++)
                        {
                            int tt = t + kt - 1;
                            if (tt < 0 || tt >= frames) continue;
                            acc += stem.Conv[(c * 4 + df) * 3 + kt] * input[(outBin * 4 + df) * frames + tt];
                        }
                    }
                    x[((long)outBin * frames + t) * 32 + c] = acc;
                }
            }
        });
        _arena.Return(input);
        _math.ApplyAffine(x, StemBins * frames, 32, stem.ConvNorm, true, options);

        int bins = StemBins;
        foreach (var block in _blocks)
        {
            var next = block.Forward(x, bins, frames, _arena, options);
            _arena.Return(x);
            x = next;
            bins /= 2;
        }

        // [4 bins][frame][256] to [frame][1024], feature = channel * 4 + bin.
        var features = _arena.Rent((long)frames * 1024);
        for (int f = 0; f < 4; f++)
            for (int t = 0; t < frames; t++)
                for (int c = 0; c < 256; c++)
                    features[(long)t * 1024 + c * 4 + f] = x[((long)f * frames + t) * 256 + c];
        _arena.Return(x);

        var z = _arena.Rent((long)frames * Dim);
        _gemm.Linear(_weights.Projection, features, 0, 1024, frames, z, 0, Dim, false, options);
        _arena.Return(features);

        var layout = new SequenceLayout(1, frames, 0, 1);
        for (int layer = 0; layer < _attention.Length; layer++)
        {
            _attention[layer].AddTo(z, frames, layout, _arena, options);
            _feedForward[layer].AddTo(z, frames, _arena, options);
        }

        var normed = _arena.Rent((long)frames * Dim);
        _math.RmsNorm(z, normed, frames, Dim, _weights.FinalGamma, options);
        _arena.Return(z);
        var head = _arena.Rent((long)frames * 2);
        _gemm.Linear(_weights.Head, normed, 0, Dim, frames, head, 0, 2, false, options);
        _arena.Return(normed);

        var beat = new float[frames];
        var downbeat = new float[frames];
        for (int t = 0; t < frames; t++)
        {
            downbeat[t] = head[t * 2 + 1];
            beat[t] = head[t * 2] + downbeat[t];
        }
        _arena.Return(head);
        return new BeatLogits(beat, downbeat);
    }
}
