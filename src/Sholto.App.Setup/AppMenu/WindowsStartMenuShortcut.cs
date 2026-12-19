using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.AppMenu;

/// <summary>Writes the Start-menu shortcut <c>&lt;MenuName&gt;.lnk</c> in <paramref name="programsDir"/> (the user's
/// Start Menu\Programs), the C# twin of get-sholto.ps1:89-97: target the Sholto executable, working folder the app
/// folder, description <see cref="SetupOptions.ShortcutDescription"/>. Saved through the shell's own <c>ShellLink</c>
/// object, so Windows reads it exactly as one it made. A failure leaves no shortcut and is not fatal: the app is
/// installed either way.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsStartMenuShortcut(string programsDir, SetupOptions options) : IAppMenuEntry
{
    private const string Extension = ".lnk";

    private readonly string _programsDir = programsDir;
    private readonly SetupOptions _options = options;

    /// <summary>Where the shortcut is written.</summary>
    public string ShortcutPath => Path.Combine(_programsDir, _options.MenuName + Extension);

    public void Write(InstallLayout layout)
    {
        try
        {
            Directory.CreateDirectory(_programsDir);
            var link = (IShellLinkW)new ShellLinkCoClass();
            try
            {
                link.SetPath(layout.AppExecutable);
                link.SetWorkingDirectory(layout.AppDir);
                link.SetDescription(_options.ShortcutDescription);
                ((IPersistFile)link).Save(ShortcutPath, fRemember: true);
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }
        catch (Exception e) when (e is COMException or IOException or UnauthorizedAccessException or InvalidCastException)
        {
            // No shortcut; the app still runs from its folder.
        }
    }
}
