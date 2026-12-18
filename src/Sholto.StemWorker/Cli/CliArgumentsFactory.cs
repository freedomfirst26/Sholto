using System.Globalization;
using Sholto.StemWorker.Inference;

namespace Sholto.StemWorker.Cli;

public sealed class CliArgumentsFactory : ICliArgumentsFactory
{
    public CliArguments Create(string[] args)
    {
        var device = StemDevicePreference.Auto;
        string? outDir = null, input = null;
        var fileName = "{stem}.{ext}";
        bool probeDevice = false, probeWeights = false, selfTest = false, timings = false;
        int? shift = null, threads = null;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            string Next() => i + 1 < args.Length ? args[++i] : throw new CliUsageException($"{a} needs a value.");
            switch (a)
            {
                case "-d": case "--device":
                    device = Next().ToLowerInvariant() switch
                    {
                        "cuda" => StemDevicePreference.Cuda,
                        "cpu" => StemDevicePreference.Cpu,
                        "auto" => StemDevicePreference.Auto,
                        var other => throw new CliUsageException($"Unknown device '{other}' (cuda, cpu or auto)."),
                    };
                    break;
                case "--out": case "-o": outDir = Next(); break;
                case "--filename": fileName = Next(); break;
                case "--probe-device": probeDevice = true; break;
                case "--probe-weights": probeWeights = true; break;
                case "--self-test": selfTest = true; break;
                case "--timings": timings = true; break;
                case "--shift-offset": shift = Number(Next(), a); break;
                case "--threads": threads = Number(Next(), a); break;
                default:
                    if (a.StartsWith('-') && a.Length > 1) throw new CliUsageException($"Unknown option {a}.");
                    if (input is not null) throw new CliUsageException("Only one input file is separated per run.");
                    input = a;
                    break;
            }
        }

        if (!fileName.Contains("{stem}")) throw new CliUsageException("--filename must contain {stem}.");
        if (!probeDevice && !probeWeights && !selfTest)
        {
            if (input is null) throw new CliUsageException("Usage: sholto-stems [-d cuda|cpu|auto] --out DIR --filename {stem}.{ext} INPUT");
            if (outDir is null) throw new CliUsageException("--out is required.");
        }
        return new CliArguments(device, outDir, fileName, input, probeDevice, probeWeights, selfTest, timings, shift, threads);
    }

    private int Number(string text, string option) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n >= 0
            ? n
            : throw new CliUsageException($"{option} needs a whole number, not '{text}'.");
}
