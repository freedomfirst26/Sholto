using System.Runtime.InteropServices;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Linux threads through glibc. Every call is best effort: a refusal returns false and changes nothing.</summary>
public sealed class LinuxThreadScheduling : IThreadScheduling
{
    private const int SchedIdle = 5;
    private const int RlimitRttime = 15;

    public int CurrentThreadId() => Native.gettid();

    public void NameCurrentThread(string name)
    {
        // The kernel keeps 15 characters plus the terminator; a longer name makes the call fail outright.
        var kept = name.Length > 15 ? name[..15] : name;
        Native.pthread_setname_np(Native.pthread_self(), kept);
    }

    public bool SetCurrentThreadIdle()
    {
        var param = new Native.SchedParam { Priority = 0 };
        // Linux treats pid 0 as the calling thread, not the whole process.
        return Native.sched_setscheduler(0, SchedIdle, ref param) == 0;
    }

    public bool SetRtTimeLimit(long microseconds)
    {
        var limit = new Native.RLimit { Current = (ulong)microseconds, Maximum = (ulong)microseconds };
        return Native.setrlimit(RlimitRttime, ref limit) == 0;
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SchedParam
        {
            public int Priority;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RLimit
        {
            public ulong Current;
            public ulong Maximum;
        }

        [DllImport("libc", EntryPoint = "gettid")]
        public static extern int gettid();

        [DllImport("libc", EntryPoint = "pthread_self")]
        public static extern nuint pthread_self();

        [DllImport("libc", EntryPoint = "pthread_setname_np")]
        public static extern int pthread_setname_np(nuint thread, [MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport("libc", EntryPoint = "sched_setscheduler")]
        public static extern int sched_setscheduler(int pid, int policy, ref SchedParam param);

        [DllImport("libc", EntryPoint = "setrlimit")]
        public static extern int setrlimit(int resource, ref RLimit limit);
    }
}
