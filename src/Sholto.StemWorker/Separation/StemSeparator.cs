// Host-side pipeline of htdemucs through ONNX Runtime. The network is the htdemucs of demucs
// (https://github.com/adefossez/demucs, MIT licence, Copyright (c) Meta Platforms, Inc. and affiliates), exported with its
// spectrogram transform moved out of the graph; the transform, the segmenting (shifts=1, split, overlap 0.25) and the
// overlap-add here are Sholto's own C# re-implementation of demucs 4.1.0's behaviour. The idea of keeping the STFT
// outside the graph is shared with sevagh/demucs.onnx (MIT); no code is copied. The weights are NOT part of Sholto: they
// are downloaded from Meta on the user's machine. See THIRD-PARTY-NOTICES.md for the licences and citations.

using System.Diagnostics;
using System.Threading.Channels;
using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Inference;
using Sholto.StemWorker.Input;

namespace Sholto.StemWorker.Separation;

/// <summary>Runs the whole separation as a three-stage pipeline: one task prepares segment k+1 (gather, transform) while
/// the network runs segment k and the inverse transforms of segment k-1 finish.</summary>
public sealed class StemSeparator(
    ISegmentPlanner planner, IOverlapAdderFactory adders, INormalisationFactory normalisations,
    IStft stft, IInverseStft inverse, StemWorkerOptions options) : IStemSeparator
{
    private readonly ISegmentPlanner _planner = planner;
    private readonly IOverlapAdderFactory _adders = adders;
    private readonly INormalisationFactory _normalisations = normalisations;
    private readonly IStft _stft = stft;
    private readonly IInverseStft _inverse = inverse;
    private readonly int _depth = Math.Max(2, options.PipelineDepth);
    private readonly StemWorkerOptions _options = options;

    public SeparatedStems Separate(IStemNetwork network, StereoAudio audio, int shiftOffset, ISeparationProgress progress,
        SeparationTimings timings, CancellationToken ct)
    {
        int length = audio.Length;
        var normalisation = _normalisations.Create(audio.Left, audio.Right);
        var plan = _planner.Plan(length, shiftOffset);
        var adder = _adders.Create(plan);

        var free = Channel.CreateUnbounded<SegmentBuffers>();
        for (int i = 0; i < _depth; i++) free.Writer.TryWrite(new SegmentBuffers());
        var prepared = Channel.CreateUnbounded<SegmentBuffers>();
        var inferred = Channel.CreateUnbounded<SegmentBuffers>();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var token = cts.Token;

        Task Stage(Func<Task> body, params ChannelWriter<SegmentBuffers>[] closing) => Task.Run(async () =>
        {
            try { await body(); foreach (var w in closing) w.TryComplete(); }
            catch (Exception ex) { cts.Cancel(); foreach (var w in closing) w.TryComplete(ex); throw; }
        }, CancellationToken.None);

        var prepare = Stage(async () =>
        {
            foreach (var segment in plan.Segments)
            {
                var buffers = await free.Reader.ReadAsync(token);
                var t0 = Stopwatch.GetTimestamp();
                buffers.Plan = segment;
                Gather(audio, normalisation, segment, buffers.Mix);
                _stft.Transform(buffers.Mix, buffers.Spectrum);
                timings.AddStft(Stopwatch.GetTimestamp() - t0);
                await prepared.Writer.WriteAsync(buffers, token);
            }
        }, prepared.Writer);

        var infer = Stage(async () =>
        {
            await foreach (var buffers in prepared.Reader.ReadAllAsync(token))
            {
                var t0 = Stopwatch.GetTimestamp();
                network.Run(buffers.Spectrum, buffers.Mix, buffers.SpectrumOut, buffers.WaveOut);
                timings.AddNetwork(Stopwatch.GetTimestamp() - t0);
                await inferred.Writer.WriteAsync(buffers, token);
            }
        }, inferred.Writer);

        var finish = Stage(async () =>
        {
            int done = 0;
            await foreach (var buffers in inferred.Reader.ReadAllAsync(token))
            {
                var t0 = Stopwatch.GetTimestamp();
                Inverse(buffers, adder);
                timings.AddInverse(Stopwatch.GetTimestamp() - t0);
                free.Writer.TryWrite(buffers);
                progress.Report(++done, plan.Segments.Count);
            }
        });

        try { Task.WaitAll(prepare, infer, finish); }
        catch (AggregateException ex) when (!ct.IsCancellationRequested)
        {
            throw ex.Flatten().InnerExceptions.FirstOrDefault(e => e is not OperationCanceledException) ?? ex.InnerException!;
        }
        ct.ThrowIfCancellationRequested();
        return adder.Finish(normalisation);
    }

    // demucs's TensorChunk.padded: SEG samples of the zero-padded, normalised track from the plan's read position.
    private void Gather(StereoAudio audio, Normalisation normalisation, SegmentPlan segment, float[] mix)
    {
        int seg = HtdemucsShape.Segment, maxShift = HtdemucsShape.MaxShift;
        for (int c = 0; c < HtdemucsShape.Channels; c++)
        {
            var source = c == 0 ? audio.Left : audio.Right;
            int baseIndex = c * seg;
            for (int i = 0; i < seg; i++)
            {
                int j = segment.ReadStart + i - maxShift;
                mix[baseIndex + i] = j >= 0 && j < audio.Length ? normalisation.Apply(source[j]) : 0f;
            }
        }
    }

    private void Inverse(SegmentBuffers buffers, IOverlapAdder adder)
    {
        Parallel.For(0, HtdemucsShape.Sources * HtdemucsShape.Channels,
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, _options.CpuThreads) },
            _inverse.CreateScratch,
            (sc, _, scratch) =>
            {
                _inverse.Compute(buffers.SpectrumOut, buffers.WaveOut, sc / HtdemucsShape.Channels, sc % HtdemucsShape.Channels, scratch);
                adder.AddChannel(sc, buffers.Plan, scratch.Output);
                return scratch;
            },
            _ => { });
        adder.AddWeight(buffers.Plan);
    }
}
