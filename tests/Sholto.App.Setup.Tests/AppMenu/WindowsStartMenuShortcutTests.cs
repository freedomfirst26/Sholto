using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using System.Text;
using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.AppMenu;

public class WindowsStartMenuShortcutTests
{
    [WindowsOnlyFact("Creates a .lnk through the Windows shell's COM ShellLink object")]
    [SupportedOSPlatform("windows")]
    public void It_writes_a_shortcut_that_points_at_the_app()
    {
        using var temp = new TempFolder();
        var appDir = Path.Combine(temp.Path, "app");
        Directory.CreateDirectory(appDir);
        var exe = Path.Combine(appDir, "Sholto.exe");
        File.WriteAllText(exe, "");
        var programs = Path.Combine(temp.Path, "Programs");
        var shortcut = new WindowsStartMenuShortcut(programs, new SetupOptions());

        shortcut.Write(new InstallLayout(temp.Path, appDir, Path.Combine(temp.Path, ".version"), exe,
            Path.Combine(appDir, "sholto-setup.exe"), ReplaceWholeAppDir: true));

        Assert.Equal(Path.Combine(programs, "Sholto.lnk"), shortcut.ShortcutPath);
        Assert.True(File.Exists(shortcut.ShortcutPath));
        var link = (IShellLinkW)new ShellLinkCoClass();
        ((IPersistFile)link).Load(shortcut.ShortcutPath, 0);
        var target = new StringBuilder(260);
        link.GetPath(target, target.Capacity, 0, 0);
        var description = new StringBuilder(260);
        link.GetDescription(description, description.Capacity);
        Assert.Equal(exe, target.ToString(), ignoreCase: true);
        Assert.Equal("Sholto DJ", description.ToString());
    }
}
