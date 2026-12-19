using System.Runtime.InteropServices;

namespace Sholto.App.SystemResources;

/// <summary>Reads <see cref="IWindowsSystemCounters"/> from kernel32: <c>GetSystemTimes</c> and <c>GlobalMemoryStatusEx</c>.
/// The constructor makes no native call. A failed call, or a call off Windows, is null; nothing throws.</summary>
public sealed class Kernel32SystemCounters : IWindowsSystemCounters
{
    private const uint MemoryStatusExLength = 64;

    public CpuTimes? ReadCpuTimes()
    {
        try
        {
            if (!Native.GetSystemTimes(out var idle, out var kernel, out var user)) return null;
            return new CpuTimes(idle.Value, kernel.Value, user.Value);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    public PhysicalMemory? ReadPhysicalMemory()
    {
        try
        {
            var status = new MemoryStatusEx { Length = MemoryStatusExLength };
            if (!Native.GlobalMemoryStatusEx(ref status)) return null;
            return new PhysicalMemory(status.TotalPhys, status.AvailPhys);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>FILETIME: a 64-bit count of 100 ns units split into two halves.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;

        public readonly ulong Value => ((ulong)High << 32) | Low;
    }

    /// <summary>MEMORYSTATUSEX; <see cref="Length"/> must be 64 before the call.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    // FORCED STATIC: P/Invoke externs
    private static class Native
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetSystemTimes(out FileTime idleTime, out FileTime kernelTime, out FileTime userTime);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
    }
}
