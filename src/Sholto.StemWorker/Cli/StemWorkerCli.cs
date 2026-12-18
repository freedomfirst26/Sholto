using System.Diagnostics;
using System.Globalization;
using Microsoft.ML.OnnxRuntime;
using Sholto.StemWorker.Inference;
using Sholto.StemWorker.Input;
using Sholto.StemWorker.Output;
using Sholto.StemWorker.Separation;
using Sholto.StemWorker.Weights;

namespace Sholto.StemWorker.Cli;

/// <summary>The command line of sholto-stems: demucs's contract (same arguments, <c>&lt;out&gt;/htdemucs/&lt;stem&gt;.wav</c>, tqdm-shaped
/// progress lines) plus <c>--probe-device</c>, <c>--probe-weights</c>, <c>--self-test</c>, <c>--shift-offset</c>, <c>--threads</c>
/// and <c>--timings</c>. Exit codes: 0 ok, 2 model unavailable, 1 anything else.</summary>
public sealed class StemWorkerCli(
    StemWorkerOptions options, ICliArgumentsFactory arguments, IStemModelPreparer model, IStemSessionFactory sessions,
    IAudioInputReader reader, IStemSeparator separator, IStemWavWriter writer, ISeparationProgress progress,
    ISelfTestSignalFactory signals) : IStemWorkerCli
{
    private readonly StemWorkerOptions _options = options;
    private readonly ICliArgumentsFactory _arguments = arguments;
    private readonly IStemModelPreparer _model = model;
    private readonly IStemSessionFactory _sessions = sessions;
    private readonly IAudioInputReader _reader = reader;
    private readonly IStemSeparator _separator = separator;
    private readonly IStemWavWriter _writer = writer;
    private readonly ISeparationProgress _progress = progress;
    private readonly ISelfTestSignalFactory _signals = signals;

    public Task<int> RunAsync(string[] args, CancellationToken ct) => Task.FromResult(Run(args, ct));

    private int Run(string[] args, CancellationToken ct)
    {
        try
        {
            var parsed = _arguments.Create(args);
            if (parsed.Threads is { } threads) _options.CpuThreads = Math.Max(1, threads);
            else if (int.TryParse(Environment.GetEnvironmentVariable("OMP_NUM_THREADS"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var omp) && omp > 0)
                _options.CpuThreads = omp;

            if (parsed.ProbeDevice)
            {
                Console.Out.WriteLine(_sessions.CudaAvailable() ? "cuda" : "cpu");
                return StemWorkerExitCodes.Ok;
            }
            if (parsed.ProbeWeights)
            {
                Console.Out.WriteLine(_model.WeightsPresent() ? "present" : "missing");
                return StemWorkerExitCodes.Ok;
            }
            return parsed.SelfTest ? SelfTest(parsed, ct) : Separate(parsed, ct);
        }
        catch (CliUsageException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return StemWorkerExitCodes.Failed;
        }
        catch (StemModelUnavailableException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return StemWorkerExitCodes.ModelUnavailable;
        }
        catch (OperationCanceledException)
        {
            return StemWorkerExitCodes.Failed;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Stem separation failed: {ex.Message}");
            return StemWorkerExitCodes.Failed;
        }
    }

    private int Separate(CliArguments parsed, CancellationToken ct)
    {
        var total = Stopwatch.StartNew();
        var graph = _model.EnsureReady(ct);
        var timings = new SeparationTimings();
        var decode = Stopwatch.StartNew();
        var audio = _reader.Read(parsed.Input!, ct);
        decode.Stop();
        var stems = Run(graph, parsed.Device, audio, parsed.ShiftOffset ?? _options.ShiftOffset, timings, ct, out var device);
        var write = Stopwatch.StartNew();
        var paths = _writer.Write(stems, Path.Combine(parsed.OutDirectory!, _options.ModelDir), parsed.FileNameTemplate);
        write.Stop();
        if (paths.Any(p => new FileInfo(p).Length == 0)) return StemWorkerExitCodes.Failed;
        if (parsed.Timings)
            Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"timings device={device.ToString().ToLowerInvariant()} audio={audio.Length / 44100.0:F1}s decode={decode.Elapsed.TotalSeconds:F2}s "
                + $"stft={timings.Stft.TotalSeconds:F2}s ort={timings.Network.TotalSeconds:F2}s istft={timings.Inverse.TotalSeconds:F2}s "
                + $"write={write.Elapsed.TotalSeconds:F2}s total={total.Elapsed.TotalSeconds:F2}s"));
        return StemWorkerExitCodes.Ok;
    }

    private int SelfTest(CliArguments parsed, CancellationToken ct)
    {
        var graph = _model.EnsureReady(ct);
        var directory = Directory.CreateTempSubdirectory("sholto-stems-selftest").FullName;
        try
        {
            var audio = _signals.Create(_options.SelfTestLength);
            var stems = Run(graph, parsed.Device, audio, parsed.ShiftOffset ?? _options.ShiftOffset, new SeparationTimings(), ct, out var device);
            var paths = _writer.Write(stems, Path.Combine(directory, _options.ModelDir), "{stem}.{ext}");
            if (paths.Count != 4 || paths.Any(p => !File.Exists(p) || new FileInfo(p).Length <= 44))
            {
                Console.Error.WriteLine("Self-test failed: a stem file is missing or empty.");
                return StemWorkerExitCodes.Failed;
            }
            Console.Out.WriteLine($"self-test ok ({device.ToString().ToLowerInvariant()})");
            return StemWorkerExitCodes.Ok;
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // A CUDA run that fails halfway (out of memory, a driver fault) is repeated on the CPU rather than failing the track.
    private SeparatedStems Run(string graph, StemDevicePreference preference, StereoAudio audio, int shift,
        SeparationTimings timings, CancellationToken ct, out StemComputeDevice device)
    {
        using var network = _sessions.Create(graph, preference);
        device = network.Device;
        _progress.Report(0, 1);
        try
        {
            return _separator.Separate(network, audio, shift, _progress, timings, ct);
        }
        catch (OnnxRuntimeException ex) when (network.Device == StemComputeDevice.Cuda && !ct.IsCancellationRequested)
        {
            Console.Error.WriteLine($"CUDA run failed, repeating on the CPU: {ex.Message}");
            using var cpu = _sessions.Create(graph, StemDevicePreference.Cpu);
            device = cpu.Device;
            return _separator.Separate(cpu, audio, shift, _progress, new SeparationTimings(), ct);
        }
    }
}
