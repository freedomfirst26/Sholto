using System.Runtime.InteropServices;

namespace Sholto.App.Audio;

/// <summary>libc <c>setenv</c>, so libpulse (loaded by miniaudio) sees the variable. Linux only; elsewhere it does nothing and says so.</summary>
public sealed class LibcProcessEnvironment(bool isLinux) : IProcessEnvironment
{
    private readonly bool _isLinux = isLinux;

    public bool Set(string name, string value)
    {
        if (!_isLinux) return false;
        try { return Libc.SetEnv(name, value, 1) == 0; }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { return false; }
    }

    // Forced: a P/Invoke extern must be static.
    private static class Libc
    {
        [DllImport("libc", EntryPoint = "setenv")]
        internal static extern int SetEnv([MarshalAs(UnmanagedType.LPStr)] string name, [MarshalAs(UnmanagedType.LPStr)] string value, int overwrite);
    }
}
