using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Sholto.App.ExternalTools.Confinement;

/// <summary>The job-object calls in kernel32. Constructing it makes no native call; off Windows every member fails
/// quietly (false, or 0 from <see cref="Create"/>) with <see cref="LastError"/> -1.</summary>
public sealed class Kernel32JobObjectApi : IJobObjectApi
{
    private const int ExtendedLimitInformationClass = 9;
    private const int CpuRateControlInformationClass = 15;
    private const uint LimitPriorityClass = 0x00000020;
    private const uint LimitKillOnJobClose = 0x00002000;
    private const uint IdlePriorityClass = 0x00000040;
    private const uint CpuRateControlEnable = 0x1;
    private const uint CpuRateControlWeightBased = 0x2;
    private const uint CpuRateControlHardCap = 0x4;
    private const int NotCalled = -1;

    private int _lastError;

    public nint Create()
    {
        try
        {
            var job = Native.CreateJobObjectW(0, null);
            if (job == 0) _lastError = Marshal.GetLastPInvokeError();
            return job;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            _lastError = NotCalled;
            return 0;
        }
    }

    public bool LimitToIdlePriority(nint job)
    {
        var info = new Native.JobObjectExtendedLimitInformation
        {
            BasicLimitInformation = new Native.JobObjectBasicLimitInformation
            {
                LimitFlags = LimitPriorityClass | LimitKillOnJobClose,
                PriorityClass = IdlePriorityClass,
            },
        };
        return Call(() => Native.SetInformationJobObject(job, ExtendedLimitInformationClass, ref info,
            (uint)Marshal.SizeOf<Native.JobObjectExtendedLimitInformation>()));
    }

    public bool SetCpuWeight(nint job, int weight) =>
        SetCpuRateControl(job, CpuRateControlEnable | CpuRateControlWeightBased, (uint)weight);

    public bool SetCpuHardCap(nint job, int rate) =>
        SetCpuRateControl(job, CpuRateControlEnable | CpuRateControlHardCap, (uint)rate);

    public bool Assign(nint job, Process process)
    {
        nint handle;
        try
        {
            handle = process.Handle;
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            _lastError = e is Win32Exception win32 ? win32.NativeErrorCode : NotCalled;
            return false;
        }
        return Call(() => Native.AssignProcessToJobObject(job, handle));
    }

    public void Close(nint job) => Call(() => Native.CloseHandle(job));

    public int LastError() => _lastError;

    /// <summary>The union in <c>JOBOBJECT_CPU_RATE_CONTROL_INFORMATION</c> holds the rate or the weight, so one
    /// field carries <paramref name="value"/> for both.</summary>
    private bool SetCpuRateControl(nint job, uint flags, uint value)
    {
        var info = new Native.JobObjectCpuRateControlInformation { ControlFlags = flags, Value = value };
        return Call(() => Native.SetInformationJobObject(job, CpuRateControlInformationClass, ref info,
            (uint)Marshal.SizeOf<Native.JobObjectCpuRateControlInformation>()));
    }

    private bool Call(Func<bool> native)
    {
        try
        {
            if (native()) return true;
            _lastError = Marshal.GetLastPInvokeError();
            return false;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            _lastError = NotCalled;
            return false;
        }
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds them and the Win32
    /// structs they take, laid out as in the Windows SDK.</summary>
    private static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct JobObjectBasicLimitInformation
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public nuint MinimumWorkingSetSize;
            public nuint MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public nuint Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct IoCounters
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct JobObjectExtendedLimitInformation
        {
            public JobObjectBasicLimitInformation BasicLimitInformation;
            public IoCounters IoInfo;
            public nuint ProcessMemoryLimit;
            public nuint JobMemoryLimit;
            public nuint PeakProcessMemoryUsed;
            public nuint PeakJobMemoryUsed;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct JobObjectCpuRateControlInformation
        {
            public uint ControlFlags;
            public uint Value;
        }

        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern nint CreateJobObjectW(nint jobAttributes, string? name);

        [DllImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetInformationJobObject(nint job, int infoClass,
            ref JobObjectExtendedLimitInformation info, uint length);

        [DllImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetInformationJobObject(nint job, int infoClass,
            ref JobObjectCpuRateControlInformation info, uint length);

        [DllImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AssignProcessToJobObject(nint job, nint process);

        [DllImport("kernel32", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(nint handle);
    }
}
