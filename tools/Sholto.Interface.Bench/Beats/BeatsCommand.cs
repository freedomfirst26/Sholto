using System.Globalization;
using System.Text;

using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Audio;

namespace Sholto.Interface.Bench.Beats;

public sealed class BeatsCommand(IAudioFileDecoder decoder, IBeatAnalyzer analyzer) : IBeatsCommand
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IBeatAnalyzer _analyzer = analyzer;

    public int Run(string[] args)
    {
        if (args.Length == 0) throw new ArgumentException("usage: beats <file> [-o out.beats]");
        string path = args[0];
        string? output = args.Length >= 3 && args[1] == "-o" ? args[2] : null;

        var samples = _decoder.Decode(path);
        var track = new DecodedTrack(path, samples, AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var beats = _analyzer.AnalyzeAsync(track).GetAwaiter().GetResult();
        watch.Stop();

        var downbeats = beats.DownbeatTimes.ToHashSet();
        var text = new StringBuilder();
        int counter = 1;
        foreach (var t in beats.BeatTimes)
        {
            counter = downbeats.Contains(t) ? 1 : counter + 1;
            text.Append(t.ToString("R", CultureInfo.InvariantCulture)).Append('\t').Append(counter).Append('\n');
        }
        if (output is null) Console.Out.Write(text);
        else File.WriteAllText(output, text.ToString());
        Console.Error.WriteLine($"{beats.BeatTimes.Length} beats, {beats.DownbeatTimes.Length} downbeats, {beats.Bpm:F2} BPM, {watch.Elapsed.TotalSeconds:F2} s");
        return 0;
    }
}
