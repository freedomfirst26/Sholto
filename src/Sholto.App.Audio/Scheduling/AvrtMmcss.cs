using System.Runtime.InteropServices;

namespace Sholto.App.Audio.Scheduling;

/// <summary>MMCSS through avrt.dll. The returned handle is never reverted: the thread it promotes ends with its output
/// device. Off Windows (or with avrt.dll missing) a join reports error <c>-1</c> instead of throwing.</summary>
public sealed class AvrtMmcss : IMmcss
{
    private const int Unreachable = -1;

    public MmcssJoin Join(string taskName)
    {
        try
        {
            uint taskIndex = 0;
            var handle = Native.AvSetMmThreadCharacteristicsW(taskName, ref taskIndex);
            return handle == IntPtr.Zero
                ? new MmcssJoin(false, 0, Marshal.GetLastPInvokeError())
                : new MmcssJoin(true, taskIndex, 0);
        }
        catch (DllNotFoundException)
        {
            return new MmcssJoin(false, 0, Unreachable);
        }
        catch (EntryPointNotFoundException)
        {
            return new MmcssJoin(false, 0, Unreachable);
        }
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [DllImport("avrt.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr AvSetMmThreadCharacteristicsW(string taskName, ref uint taskIndex);
    }
}
