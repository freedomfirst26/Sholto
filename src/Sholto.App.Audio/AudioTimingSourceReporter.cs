namespace Sholto.App.Audio;

/// <summary>Wraps the timing reporter and remembers where the open device's timing comes from, so it can be read on demand as well
/// as logged on the timer. Nothing here runs on the audio thread.</summary>
public sealed class AudioTimingSourceReporter(IAudioTimingReporter inner) : IAudioTimingReporter, IAudioTimingSource
{
    private readonly IAudioTimingReporter _inner = inner;
    private volatile Func<AudioTimingSummary?>? _source;

    public void Start(Func<AudioTimingSummary?> source)
    {
        _source = source;
        _inner.Start(source);
    }

    public void Stop()
    {
        _inner.Stop();
        _source = null;
    }

    public AudioTimingSummary? Read() => _source?.Invoke();
}
