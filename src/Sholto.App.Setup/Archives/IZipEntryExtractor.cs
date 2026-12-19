namespace Sholto.App.Setup.Archives;

/// <summary>Unpacks zip files (release archives, Python wheels).</summary>
public interface IZipEntryExtractor
{
    /// <summary>Writes every entry whose path matches one of <paramref name="patterns"/> (globs, <c>**</c> allowed)
    /// straight into <paramref name="folder"/>, dropping its folders. Returns how many files were written.</summary>
    int ExtractFlat(string zipPath, IReadOnlyList<string> patterns, string folder);

    /// <summary>Unpacks every entry into <paramref name="folder"/>, keeping its folders.</summary>
    void ExtractAll(string zipPath, string folder);
}
