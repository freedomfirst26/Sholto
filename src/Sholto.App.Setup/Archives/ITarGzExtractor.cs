namespace Sholto.App.Setup.Archives;

/// <summary>Unpacks a .tar.gz (the Linux release archive).</summary>
public interface ITarGzExtractor
{
    /// <summary>Unpacks every entry into <paramref name="folder"/>, keeping its folders and file modes.</summary>
    void ExtractAll(string archivePath, string folder);
}
