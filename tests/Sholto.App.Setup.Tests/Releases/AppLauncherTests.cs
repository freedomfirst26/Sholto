using System.Runtime.Versioning;
using Sholto.App.Setup.Paths;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class AppLauncherTests
{
    private sealed class FixedPath(string value) : IEnvironmentPath
    {
        private readonly string _value = value;

        public string Current() => _value;
    }

    [LinuxOnlyFact("runs a shell script as the fake Sholto")]
    [SupportedOSPlatform("linux")]
    public async Task It_starts_sholto_in_its_folder_with_the_current_path()
    {
        using var folder = new TempFolder();
        var app = Path.Combine(folder.Path, "Sholto");
        var output = Path.Combine(folder.Path, "seen.txt");
        File.WriteAllText(app, $"#!/bin/sh\nprintf '%s|%s' \"$PATH\" \"$(pwd)\" > '{output}.tmp' && mv '{output}.tmp' '{output}'\n");
        File.SetUnixFileMode(app, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var layout = new InstallLayout(folder.Path, folder.Path, Path.Combine(folder.Path, ".version"), app,
            Path.Combine(folder.Path, "sholto-setup"), ReplaceWholeAppDir: false);

        new AppLauncher(new FixedPath("/usr/bin:/bin:/opt/fresh-tools")).Launch(layout);

        for (var i = 0; i < 100 && !File.Exists(output); i++) await Task.Delay(50);
        Assert.Equal("/usr/bin:/bin:/opt/fresh-tools|" + folder.Path, File.ReadAllText(output));
    }
}
