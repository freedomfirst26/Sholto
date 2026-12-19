using System.IO.Compression;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Archives;

public sealed class ZipEntryExtractorTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly ZipEntryExtractor _extractor = new(new GlobRegexFactory());

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Matching_entries_land_flat()
    {
        var zip = Zip(("nvidia/cudnn/lib/libcudnn.so.9", "a"), ("nvidia/cu13/lib/libcudart.so.13", "b"),
            ("nvidia/cudnn/include/cudnn.h", "c"));
        var folder = Path.Combine(_temp.Path, "out");

        var written = _extractor.ExtractFlat(zip, ["nvidia/**/lib/*.so*"], folder);

        Assert.Equal(2, written);
        Assert.Empty(Directory.GetDirectories(folder));
        Assert.Equal(["libcudart.so.13", "libcudnn.so.9"], Directory.GetFiles(folder).Select(Path.GetFileName).Order());
        Assert.Equal("a", File.ReadAllText(Path.Combine(folder, "libcudnn.so.9")));
    }

    [Fact]
    public void An_existing_file_is_overwritten()
    {
        var zip = Zip(("lib/x.so", "new"));
        var folder = Path.Combine(_temp.Path, "out");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "x.so"), "old");

        _extractor.ExtractFlat(zip, ["lib/*.so"], folder);

        Assert.Equal("new", File.ReadAllText(Path.Combine(folder, "x.so")));
    }

    [Fact]
    public void No_match_writes_nothing_and_returns_zero()
    {
        var zip = Zip(("nvidia/cu13/include/x.h", "a"));
        var folder = Path.Combine(_temp.Path, "out");

        var written = _extractor.ExtractFlat(zip, ["nvidia/**/lib/*.so*"], folder);

        Assert.Equal(0, written);
        Assert.False(Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any());
    }

    [Fact]
    public void ExtractAll_keeps_the_layout()
    {
        var zip = Zip(("Sholto.exe", "app"), ("Themes/dark.json", "{}"), ("models/beat.sbm", "m"));
        var folder = Path.Combine(_temp.Path, "out");

        _extractor.ExtractAll(zip, folder);

        Assert.Equal("app", File.ReadAllText(Path.Combine(folder, "Sholto.exe")));
        Assert.Equal("{}", File.ReadAllText(Path.Combine(folder, "Themes", "dark.json")));
        Assert.Equal("m", File.ReadAllText(Path.Combine(folder, "models", "beat.sbm")));
    }

    private string Zip(params (string Path, string Text)[] entries)
    {
        var path = Path.Combine(_temp.Path, Guid.NewGuid().ToString("N") + ".zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, text) in entries)
        {
            using var writer = new StreamWriter(zip.CreateEntry(name).Open());
            writer.Write(text);
        }
        return path;
    }
}
