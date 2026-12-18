namespace Sholto.App.Audio.Scheduling;

/// <summary>No RealtimeKit (Windows, or a machine without it): nothing is ever granted.</summary>
public sealed class NullRealtimeKit : IRealtimeKit
{
    public int TryMakeRealtime(int processId, int threadId, int priority) => 0;

    public bool TryMakeHighPriority(int processId, int threadId, int nice, out int granted)
    {
        granted = 0;
        return false;
    }
}
