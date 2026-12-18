using System.Diagnostics;
using System.Runtime.InteropServices;
using Sholto.StemWorker.Dsp;

namespace Sholto.StemWorker.Input;

/// <summary>Decodes with ffmpeg, streamed from its stdout as interleaved little-endian floats, the way demucs's own
/// ffmpeg fallback reads (<c>-ac 2 -ar 44100</c>). Mono is duplicated to both channels by ffmpeg.</summary>
public sealed class FfmpegAudioInputReader(StemWorkerOptions options) : IAudioInputReader
{
    private readonly string _ffmpeg = options.FfmpegPath;

    public StereoAudio Read(string path, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(_ffmpeg) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var a in new[] { "-v", "error", "-nostdin", "-i", path, "-f", "f32le", "-ac", "2", "-ar", HtdemucsShape.SampleRate.ToString(), "-" })
            psi.ArgumentList.Add(a);
        using var process = Process.Start(psi) ?? throw new IOException("Could not start ffmpeg.");
        var errors = process.StandardError.ReadToEndAsync();
        var chunks = new List<byte[]>();
        long total = 0;
        using (var stdout = process.StandardOutput.BaseStream)
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var chunk = new byte[1 << 22];
                int filled = 0;
                while (filled < chunk.Length)
                {
                    int n = stdout.Read(chunk, filled, chunk.Length - filled);
                    if (n == 0) break;
                    filled += n;
                }
                if (filled == 0) break;
                if (filled < chunk.Length) Array.Resize(ref chunk, filled);
                chunks.Add(chunk);
                total += filled;
                if (filled < (1 << 22)) break;
            }
        }
        process.WaitForExit();
        if (process.ExitCode != 0 || total < 8)
            throw new IOException($"ffmpeg could not decode {path}: {errors.GetAwaiter().GetResult().Trim()}");

        int frames = (int)(total / 8);
        var left = new float[frames];
        var right = new float[frames];
        var bytes = new byte[total];
        long at = 0;
        foreach (var c in chunks) { Buffer.BlockCopy(c, 0, bytes, (int)at, c.Length); at += c.Length; }
        var samples = MemoryMarshal.Cast<byte, float>(bytes.AsSpan(0, frames * 8));
        for (int i = 0; i < frames; i++) { left[i] = samples[2 * i]; right[i] = samples[2 * i + 1]; }
        return new StereoAudio(left, right);
    }
}
