namespace Sholto.App.Analysis.Scheduling;

/// <summary>What the app asks of the operating system about its own threads: who am I, a name for the thread
/// monitor, drop me to the idle class, and the real-time CPU limit rtkit insists on. Linux does it; elsewhere
/// <see cref="NullThreadScheduling"/> does nothing.</summary>
public interface IThreadScheduling
{
    /// <summary>The kernel thread id of the calling thread, or 0 when the platform has none.</summary>
    int CurrentThreadId();

    /// <summary>Names the calling thread (at most 15 characters are kept) so it shows in <c>ps -L</c> and <c>top -H</c>.</summary>
    void NameCurrentThread(string name);

    /// <summary>Puts the calling thread in the idle scheduling class (SCHED_IDLE): it runs only when no other thread wants the CPU.
    /// Lowering your own priority needs no privilege. False when it was refused or is unsupported.</summary>
    bool SetCurrentThreadIdle();

    /// <summary>Sets the process's RLIMIT_RTTIME (microseconds a real-time thread may run without sleeping),
    /// which rtkit requires before it grants real-time. False when refused or unsupported.</summary>
    bool SetRtTimeLimit(long microseconds);
}
