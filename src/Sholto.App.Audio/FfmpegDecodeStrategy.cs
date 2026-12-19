using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Audio;

/// <summary>M4A/AAC (and, as a faster alternative to NLayer, MP3 — see
/// <see cref="FallbackDecodeStrategy"/>) via an external ffmpeg process. No in-process decoder in the
/// current dependency set handles AAC on Linux: NAudio's AAC path needs
/// MediaFoundation (Windows-only), and SoundFlow/miniaudio has no AAC decoder either.
/// ffmpeg is already a required runtime dependency (installed by install.sh), so this shells out to it rather than pulling in a new library —
/// the same subprocess pattern stem worker uses.
/// ffmpeg decodes and resamples straight to the target format, so its stdout is
/// already 48 kHz stereo float32 with no further conversion needed.
///
/// Deliberately NOT run through <c>ExternalToolRunner</c>: this is a streaming
/// decoder whose stdout is consumed as a live pipe straight into the audio path. It
/// has no completed-postcondition shape, and buffering its output the way the runner
/// does for a batch tool would break decoding.</summary>
public sealed class FfmpegDecodeStrategy(
    string ffmpegPath,
    IBackgroundCommandFactory? background = null,
    IBatchRunContext? batch = null,
    IProcessConfiner? confiner = null) : IAudioDecodeStrategy
{
    // A decode inside a whole-library analysis runs at idle priority. A decode for a track the DJ is loading does not:
    // they are waiting on it.
    private readonly IBackgroundCommandFactory? _background = background;
    private readonly IBatchRunContext? _batch = batch;
    // On Windows the batch decode is lowered after it starts; Linux's exec wrapper already lowered it.
    private readonly IProcessConfiner _confiner = confiner ?? new NoProcessConfiner();

    // Resolved once at bootstrap (App.axaml.cs, via ExternalToolFinder) and handed
    // in as a plain value — this class does no lookup of its own.
    private readonly string _ffmpegPath = ffmpegPath;

    public bool CanDecode(string extension) =>
        extension is ".m4a" or ".aac" or ".mp4" or ".mp3";

    public float[] Decode(string filePath)
    {
        string[] args =
        [
            "-v", "error", "-nostdin", "-i", filePath, "-vn", "-f", "f32le",
            "-ac", AudioFileDecoder.TargetChannels.ToString(),
            "-ar", AudioFileDecoder.TargetSampleRate.ToString(),
            "-",
        ];
        bool inBackground = _background is not null && _batch is { InBatch: true };
        IBackgroundCommandFactory commands = inBackground ? _background! : new DirectCommandFactory();
        var psi = commands.Create(_ffmpegPath, args);
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.UseShellExecute = false;

        Process proc;
        try
        {
            proc = Process.Start(psi)!;
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException(
                "Couldn't launch ffmpeg to decode this file. Install ffmpeg " +
                "(run install.sh, or `sudo apt install ffmpeg`) and try again.", ex);
        }

        using (proc)
        using (inBackground ? _confiner.Confine(proc) : null)
        {
            // Read stderr on its own task so a chatty stderr pipe can't fill up and
            // deadlock against stdout while we're still reading it.
            var stderrTask = proc.StandardError.ReadToEndAsync();

            using var stdout = proc.StandardOutput.BaseStream;
            using var buffer = new MemoryStream();
            stdout.CopyTo(buffer);

            string stderr = stderrTask.GetAwaiter().GetResult();
            proc.WaitForExit();

            if (proc.ExitCode != 0)
                throw new InvalidOperationException(
                    $"ffmpeg failed to decode '{filePath}' (exit {proc.ExitCode}): {stderr}");

            byte[] bytes = buffer.GetBuffer();
            int byteCount = (int)buffer.Length;
            // Trim to a whole number of floats before reinterpreting.
            int floatCount = byteCount / sizeof(float);
            return MemoryMarshal.Cast<byte, float>(bytes.AsSpan(0, floatCount * sizeof(float))).ToArray();
        }
    }
}
