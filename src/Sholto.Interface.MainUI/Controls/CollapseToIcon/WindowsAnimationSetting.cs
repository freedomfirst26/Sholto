using System.Runtime.InteropServices;

namespace Sholto.Interface.MainUI.Controls.CollapseToIcon;

/// <summary>Reads the Windows "Animation effects" switch (Settings &gt; Accessibility &gt; Visual effects)
/// through <c>SystemParametersInfoW(SPI_GETCLIENTAREAANIMATION)</c> in user32. A failed call or a missing
/// user32 (any OS but Windows) reads as null.</summary>
public sealed class WindowsAnimationSetting : IDesktopAnimationSetting
{
    private const uint SpiGetClientAreaAnimation = 0x1042;

    public string? Read()
    {
        try
        {
            if (!Native.SystemParametersInfoW(SpiGetClientAreaAnimation, 0, out var enabled, 0)) return null;
            return enabled != 0 ? "true" : "false";
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [DllImport("user32", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, out int pvParam, uint fWinIni);
    }
}
