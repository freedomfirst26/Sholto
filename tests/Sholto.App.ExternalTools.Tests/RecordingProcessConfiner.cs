using System.Diagnostics;

using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.ExternalTools.Tests;

/// <summary>Records each confinement and its release as "confine" and "release-confine" in a shared event list.</summary>
internal sealed class RecordingProcessConfiner(List<string> events) : IProcessConfiner
{
    private readonly List<string> _events = events;

    public int Count { get; private set; }

    public IDisposable Confine(Process process)
    {
        lock (_events)
        {
            Count++;
            _events.Add("confine");
        }
        return new Release(_events);
    }

    private sealed class Release(List<string> events) : IDisposable
    {
        private readonly List<string> _events = events;

        public void Dispose()
        {
            lock (_events) _events.Add("release-confine");
        }
    }
}
