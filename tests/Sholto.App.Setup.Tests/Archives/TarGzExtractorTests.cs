using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Archives;

public sealed class TarGzExtractorTests : IDisposable
{
    private const UnixFileMode Executable = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    private readonly TempFolder _temp = new();
    private readonly TarGzExtractor _extractor = new();

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void It_keeps_the_layout()
    {
        var archive = TarGz(("Sholto", "app", Executable), ("Themes/dark.json", "{}", UnixFileMode.UserRead | UnixFileMode.UserWrite));
        var folder = Path.Combine(_temp.Path, "out");

        _extractor.ExtractAll(archive, folder);

        Assert.Equal("app", File.ReadAllText(Path.Combine(folder, "Sholto")));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(folder, "Themes", "dark.json")));
    }

    [Fact]
    public void It_unpacks_over_an_existing_install()
    {
        var folder = Path.Combine(_temp.Path, "out");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "Sholto"), "old");
        File.WriteAllText(Path.Combine(folder, "user-notes.txt"), "mine");

        _extractor.ExtractAll(TarGz(("Sholto", "new", Executable)), folder);

        Assert.Equal("new", File.ReadAllText(Path.Combine(folder, "Sholto")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(folder, "user-notes.txt")));
    }

    [LinuxOnlyFact("Unix file modes")]
    public void It_keeps_the_executable_bit()
    {
        var folder = Path.Combine(_temp.Path, "out");

        _extractor.ExtractAll(TarGz(("Sholto", "app", Executable)), folder);

        Assert.True(File.GetUnixFileMode(Path.Combine(folder, "Sholto")).HasFlag(UnixFileMode.UserExecute));
    }

    private string TarGz(params (string Path, string Text, UnixFileMode Mode)[] entries)
    {
        var path = Path.Combine(_temp.Path, Guid.NewGuid().ToString("N") + ".tar.gz");
        using var file = File.Create(path);
        using var gzip = new GZipStream(file, CompressionLevel.Fastest);
        using var tar = new TarWriter(gzip, TarEntryFormat.Pax);
        foreach (var (name, text, mode) in entries)
        {
            var entry = new PaxTarEntry(TarEntryType.RegularFile, name)
            {
                Mode = mode,
                DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)),
            };
            tar.WriteEntry(entry);
        }
        return path;
    }
}
