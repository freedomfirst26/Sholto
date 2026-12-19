namespace Sholto.App.Setup.Tests;

/// <summary>Pins every <see cref="SetupOptions"/> default to the value the installer scripts used.</summary>
public sealed class SetupOptionsTests
{
    [Fact]
    public void Defaults_are_todays_values()
    {
        var options = new SetupOptions();

        Assert.Equal("freedomfirst26/sholto", options.Repository);
        Assert.Equal("https://api.github.com/repos/freedomfirst26/sholto/releases", options.ReleasesApi);
        Assert.Equal("sholto-setup", options.UserAgent);
        Assert.Equal("sholto-linux-x64.tar.gz", options.LinuxArchive);
        Assert.Equal("sholto-windows-x64.zip", options.WindowsArchive);
        Assert.Equal(["ffmpeg", "libpulse0", "libfontconfig1", "libglib2.0-0"], options.AptPackages);
        Assert.Equal("/usr/lib/x86_64-linux-gnu", options.LinuxLibraryDir);
        Assert.Equal("Gyan.FFmpeg", options.FfmpegWingetId);
        Assert.Equal("sholto", options.LinuxInstallFolder);
        Assert.Equal("Sholto", options.WindowsInstallFolder);
        Assert.Equal("app", options.WindowsAppFolder);
        Assert.Equal(".version", options.VersionFileName);
        Assert.Equal("sholto.png", options.IconFileName);
        Assert.Equal("Sholto", options.MenuName);
        Assert.Equal("DJ software for the Pioneer DDJ-FLX4", options.MenuComment);
        Assert.Equal("Sholto DJ", options.ShortcutDescription);
        Assert.Equal("AudioVideo;Audio;Music;", options.DesktopCategories);
        Assert.Equal(3, options.DownloadAttempts);
        Assert.Equal(TimeSpan.FromMinutes(2), options.DownloadStallTimeout);
        Assert.Equal(TimeSpan.FromMinutes(30), options.SelfTestTimeout);
        Assert.Equal(TimeSpan.FromSeconds(10), options.DriverProbeTimeout);
        Assert.Equal(["install-deps.sh", "sholto-deps.sh", "get-sholto.sh"], options.RetiredLinuxFiles);
    }
}
