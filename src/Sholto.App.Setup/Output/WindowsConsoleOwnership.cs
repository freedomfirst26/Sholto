using System.Runtime.Versioning;
using System.Runtime.InteropServices;

namespace Sholto.App.Setup.Output;

/// <summary>Asks <c>GetConsoleProcessList</c> how many processes share this console: just this one means Windows made
/// the console for it (double-clicked in Explorer); two or more means it was started from a terminal. No console, or
/// a failed call, reads as false.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsConsoleOwnership : IConsoleOwnership
{
    /// <summary>Room for this process and the shell that started it; any more only tells us the same thing.</summary>
    private const int ListLength = 2;

    public bool OwnsConsole()
    {
        try
        {
            var list = new uint[ListLength];
            return Native.GetConsoleProcessList(list, (uint)list.Length) == 1;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [DllImport("kernel32", EntryPoint = "GetConsoleProcessList", SetLastError = true)]
        public static extern uint GetConsoleProcessList([Out] uint[] lpdwProcessList, uint dwProcessCount);
    }
}
