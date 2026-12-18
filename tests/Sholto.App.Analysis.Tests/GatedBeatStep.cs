using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Analysis.Tests;

/// <summary>A beat analyser that records when it was asked and then waits for the test, standing in for the neural tracker.</summary>
internal sealed class GatedBeatStep : IBeatAnalyzer
{
    private readonly TaskCompletionSource<DetectedBeats> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _started;

    public bool Started => Volatile.Read(ref _started) == 1;

    public void Complete() => _result.SetResult(new DetectedBeats(120, [0.0, 0.5, 1.0, 1.5], [0.0]));

    public Task<DetectedBeats> AnalyzeAsync(DecodedTrack track, CancellationToken ct = default)
    {
        Volatile.Write(ref _started, 1);
        return _result.Task;
    }
}
