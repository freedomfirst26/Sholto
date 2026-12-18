using System.Collections.Concurrent;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

/// <summary>Records which threads were named and dropped to idle, and does nothing else.</summary>
internal sealed class RecordingThreadScheduling : IThreadScheduling
{
    public ConcurrentBag<string> Named { get; } = [];
    public ConcurrentBag<int> Idled { get; } = [];

    public int CurrentThreadId() => Environment.CurrentManagedThreadId;
    public void NameCurrentThread(string name) => Named.Add(name);

    public bool SetCurrentThreadIdle()
    {
        Idled.Add(Environment.CurrentManagedThreadId);
        return true;
    }

    public bool SetRtTimeLimit(long microseconds) => true;
}
