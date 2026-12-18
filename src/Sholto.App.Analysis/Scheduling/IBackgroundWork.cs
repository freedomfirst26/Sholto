namespace Sholto.App.Analysis.Scheduling;

/// <summary>Runs CPU-heavy analysis work (waveform peaks, the key estimate, decoding) off the UI and audio threads, at
/// the lowest priority. Not for work the DJ is waiting on to play a track: that stays on the thread pool.</summary>
public interface IBackgroundWork
{
    Task RunAsync(Action work, CancellationToken ct = default);

    Task<T> RunAsync<T>(Func<T> work, CancellationToken ct = default);
}
