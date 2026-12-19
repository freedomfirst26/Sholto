using System.Runtime.InteropServices;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Windows threads through kernel32. Every call is best effort: a refusal, or a missing kernel32 off
/// Windows, returns false (or 0) and changes nothing; nothing throws. The constructor makes no native call.</summary>
public sealed class WindowsThreadScheduling : IThreadScheduling
{
    /// <summary>THREAD_MODE_BACKGROUND_BEGIN: lowers the thread's CPU, I/O and memory priority together.</summary>
    private const int ThreadModeBackgroundBegin = 0x00010000;

    /// <summary>ERROR_THREAD_MODE_ALREADY_BACKGROUND: the thread was already in background mode, which is what was asked.</summary>
    private const int ErrorThreadModeAlreadyBackground = 402;

    public int CurrentThreadId()
    {
        try
        {
            return (int)Native.GetCurrentThreadId();
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return 0;
        }
    }

    public void NameCurrentThread(string name)
    {
        try
        {
            // An HRESULT failure only loses the debugger/ETW label; nothing to report.
            Native.SetThreadDescription(Native.GetCurrentThread(), name);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
        }
    }

    public bool SetCurrentThreadIdle()
    {
        try
        {
            if (Native.SetThreadPriority(Native.GetCurrentThread(), ThreadModeBackgroundBegin)) return true;
            return Marshal.GetLastPInvokeError() == ErrorThreadModeAlreadyBackground;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>RLIMIT_RTTIME is an rtkit (Linux) requirement; Windows has no equivalent, so this never calls out.</summary>
    public bool SetRtTimeLimit(long microseconds) => false;

    // FORCED STATIC: P/Invoke externs
    private static class Native
    {
        [DllImport("kernel32", EntryPoint = "GetCurrentThreadId")]
        public static extern uint GetCurrentThreadId();

        /// <summary>A pseudo-handle for the calling thread; it needs no CloseHandle.</summary>
        [DllImport("kernel32", EntryPoint = "GetCurrentThread")]
        public static extern nint GetCurrentThread();

        [DllImport("kernel32", EntryPoint = "SetThreadDescription", CharSet = CharSet.Unicode)]
        public static extern int SetThreadDescription(nint thread, string description);

        [DllImport("kernel32", EntryPoint = "SetThreadPriority", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetThreadPriority(nint thread, int priority);
    }
}
