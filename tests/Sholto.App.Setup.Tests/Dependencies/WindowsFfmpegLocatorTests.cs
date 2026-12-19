using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Dependencies;

public class WindowsFfmpegLocatorTests
{
    private readonly SetupOptions _options = new();

    [Fact]
    public void It_finds_ffmpeg_on_the_path()
    {
        using var temp = new TempFolder();
        var empty = Folder(temp, "empty");
        var exe = File(Folder(temp, "ff", "bin"), "ffmpeg.exe");

        Assert.Equal(exe, Locator(temp).Find($"{empty};{Path.GetDirectoryName(exe)}"));
    }

    [Fact]
    public void Behind_a_symlink_it_gives_the_real_file()
    {
        using var temp = new TempFolder();
        var real = File(Folder(temp, "WinGet", "Packages", "Gyan.FFmpeg_x", "ffmpeg-8", "bin"), "ffmpeg.exe");
        var links = Folder(temp, "WinGet", "Links");
        System.IO.File.CreateSymbolicLink(Path.Combine(links, "ffmpeg.exe"), real);

        Assert.Equal(real, Locator(temp).Find(links));
    }

    [Fact]
    public void Off_the_path_it_falls_back_to_wingets_package_folder()
    {
        using var temp = new TempFolder();
        var packages = Folder(temp, "Microsoft", "WinGet", "Packages");
        Folder(temp, "Microsoft", "WinGet", "Packages", "Other.Tool_x");
        File(Path.Combine(packages, "Other.Tool_x"), "ffmpeg.exe");
        var exe = File(Folder(temp, "Microsoft", "WinGet", "Packages", "Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe",
            "ffmpeg-8.0-full_build-shared", "bin"), "ffmpeg.exe");

        Assert.Equal(exe, Locator(temp).Find(Folder(temp, "empty")));
    }

    [Fact]
    public void Nowhere_is_null()
    {
        using var temp = new TempFolder();

        Assert.Null(Locator(temp).Find(Folder(temp, "empty")));
    }

    private WindowsFfmpegLocator Locator(TempFolder temp) => new(temp.Path, _options);

    private string Folder(TempFolder temp, params string[] parts)
    {
        var folder = Path.Combine([temp.Path, .. parts]);
        Directory.CreateDirectory(folder);
        return folder;
    }

    private string File(string folder, string name)
    {
        var file = Path.Combine(folder, name);
        System.IO.File.WriteAllText(file, "");
        return file;
    }
}
