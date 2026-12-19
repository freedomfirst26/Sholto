using System.Formats.Tar;
using System.IO.Compression;

namespace Sholto.App.Setup.Archives;

/// <summary>The real <see cref="ITarGzExtractor"/>: <see cref="GZipStream"/> into <see cref="TarFile"/>, which keeps
/// each entry's file mode (the executable bit on <c>Sholto</c> and <c>sholto-stems</c>) on Unix.</summary>
public sealed class TarGzExtractor : ITarGzExtractor
{
    public void ExtractAll(string archivePath, string folder)
    {
        Directory.CreateDirectory(folder);
        using var file = File.OpenRead(archivePath);
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        TarFile.ExtractToDirectory(gzip, folder, overwriteFiles: true);
    }
}
