using System.IO.Compression;

namespace Sholto.App.Setup.Archives;

/// <summary>The real <see cref="IZipEntryExtractor"/>, over <see cref="ZipFile"/>. Entry paths are matched with
/// <c>/</c> separators (a zip written on Windows with <c>\</c> is normalised first).</summary>
public sealed class ZipEntryExtractor(IGlobRegexFactory globs) : IZipEntryExtractor
{
    private readonly IGlobRegexFactory _globs = globs;

    public int ExtractFlat(string zipPath, IReadOnlyList<string> patterns, string folder)
    {
        var regexes = patterns.Select(_globs.Create).ToList();
        var written = 0;
        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var entry in zip.Entries)
        {
            if (entry.Name.Length == 0) continue; // a folder entry
            var path = entry.FullName.Replace('\\', '/');
            if (!regexes.Any(regex => regex.IsMatch(path))) continue;

            Directory.CreateDirectory(folder);
            entry.ExtractToFile(Path.Combine(folder, entry.Name), overwrite: true);
            written++;
        }
        return written;
    }

    public void ExtractAll(string zipPath, string folder)
    {
        Directory.CreateDirectory(folder);
        ZipFile.ExtractToDirectory(zipPath, folder, overwriteFiles: true);
    }
}
