using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Sholto.App.Setup.Paths;

/// <summary>Broadcasts <c>WM_SETTINGCHANGE</c> with <c>"Environment"</c> to every top-level window, the documented way to
/// tell Explorer (and so every program started from it) that the User PATH changed. A hung window is skipped
/// (<c>SMTO_ABORTIFHUNG</c>) and the wait is capped, so a stuck program cannot stall the installer.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSettingChangeBroadcaster : ISettingChangeBroadcaster
{
    private const nint HwndBroadcast = 0xffff;
    private const uint WmSettingChange = 0x001A;
    private const uint SmtoAbortIfHung = 0x0002;
    private const uint TimeoutMilliseconds = 5000;
    private const string Environment = "Environment";

    public void EnvironmentChanged()
    {
        try
        {
            Native.SendMessageTimeoutW(HwndBroadcast, WmSettingChange, 0, Environment, SmtoAbortIfHung,
                TimeoutMilliseconds, out _);
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [DllImport("user32", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern nint SendMessageTimeoutW(nint hWnd, uint msg, nuint wParam, string lParam, uint fuFlags,
            uint uTimeout, out nuint lpdwResult);
    }
}
