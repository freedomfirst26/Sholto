using Microsoft.ML.OnnxRuntime;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Gpu;

/// <summary>The beat network as an ONNX Runtime session. The graph's sum head is inside it, so its two outputs are the final logits.</summary>
public sealed class OnnxBeatNetwork(InferenceSession session) : IBeatNetwork, IDisposable
{
    private const int Mels = 128;

    private readonly InferenceSession _session = session;
    private readonly RunOptions _run = new();
    private readonly string _input = session.InputNames[0];
    private readonly string[] _outputs = ["beat", "downbeat"];

    public int MaxFrames => 1500;

    public BeatLogits Forward(float[] spectrogram, int frames, ParallelOptions options)
    {
        if (frames > MaxFrames) throw new ArgumentOutOfRangeException(nameof(frames), "Window is longer than the network accepts.");
        options.CancellationToken.ThrowIfCancellationRequested();
        using var input = OrtValue.CreateTensorValueFromMemory(OrtMemoryInfo.DefaultInstance,
            spectrogram.AsMemory(0, frames * Mels), [1L, frames, Mels]);
        using var results = _session.Run(_run, [_input], [input], _outputs);
        return new BeatLogits(results[0].GetTensorDataAsSpan<float>()[..frames].ToArray(), results[1].GetTensorDataAsSpan<float>()[..frames].ToArray());
    }

    public void TrimMemory()
    {
        // The session is kept for the life of the app.
    }

    public void Dispose()
    {
        _run.Dispose();
        _session.Dispose();
    }
}
