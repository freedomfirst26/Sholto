namespace Sholto.App.SystemResources;

/// <summary>The whole computer's CPU time counters since boot, as Windows' <c>GetSystemTimes</c> reports them.</summary>
/// <param name="Idle">Time all processors spent idle, in 100 ns units.</param>
/// <param name="Kernel">Time spent in kernel mode, in 100 ns units. Includes <paramref name="Idle"/>.</param>
/// <param name="User">Time spent in user mode, in 100 ns units.</param>
public readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);
