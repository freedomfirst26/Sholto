namespace Sholto.App.Audio.Scheduling;

/// <summary>The desktop's RealtimeKit service, which lets an ordinary user's thread be made real-time or high priority.</summary>
public interface IRealtimeKit
{
    /// <summary>Asks for SCHED_RR at <paramref name="priority"/> (clamped to the service's maximum). Returns the priority granted, or 0 when refused.</summary>
    int TryMakeRealtime(int processId, int threadId, int priority);

    /// <summary>Asks for a nice value (clamped to the service's minimum). Returns true when granted; <paramref name="granted"/> is the value set.</summary>
    bool TryMakeHighPriority(int processId, int threadId, int nice, out int granted);
}
