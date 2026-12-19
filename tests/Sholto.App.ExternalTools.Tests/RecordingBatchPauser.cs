namespace Sholto.App.ExternalTools.Tests;

/// <summary>Records each tracking and its release as "track" and "release-track" in a shared event list.</summary>
internal sealed class RecordingBatchPauser(List<string> events) : IBatchProcessPauser
{
    private readonly List<string> _events = events;

    public IDisposable Track(int pid)
    {
        lock (_events) _events.Add("track");
        return new Release(_events);
    }

    private sealed class Release(List<string> events) : IDisposable
    {
        private readonly List<string> _events = events;

        public void Dispose()
        {
            lock (_events) _events.Add("release-track");
        }
    }
}
