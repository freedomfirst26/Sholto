using System.Runtime.Versioning;
using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Sholto.App.Setup.Archives;
using Sholto.App.Setup.Downloads;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class AppFolderInstallerTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly RecordingConsole _console = new();
    private readonly FakeDownloader _downloader = new();

    public void Dispose() => _temp.Dispose();

    /// <summary>"Downloads" by writing the archive bytes the test gave it, or fails when there are none.</summary>
    private sealed class FakeDownloader : IVerifiedDownloader
    {
        public byte[]? Archive { get; set; }

        public string? Destination { get; private set; }

        public Task<bool> DownloadAsync(Uri url, string? sha256, string destination, CancellationToken ct)
        {
            Destination = destination;
            if (Archive is null) return Task.FromResult(false);
            File.WriteAllBytes(destination, Archive);
            return Task.FromResult(true);
        }
    }

    /// <summary>Stands in for Task 3's extractors with the framework's own unpackers.</summary>
    private sealed class FrameworkZip : IZipEntryExtractor
    {
        public int ExtractFlat(string zipPath, IReadOnlyList<string> patterns, string folder) =>
            throw new NotSupportedException();

        public void ExtractAll(string zipPath, string folder) =>
            ZipFile.ExtractToDirectory(zipPath, folder, overwriteFiles: true);
    }

    private sealed class FrameworkTarGz : ITarGzExtractor
    {
        public void ExtractAll(string archivePath, string folder)
        {
            using var file = File.OpenRead(archivePath);
            using var gzip = new GZipStream(file, CompressionMode.Decompress);
            TarFile.ExtractToDirectory(gzip, folder, overwriteFiles: true);
        }
    }

    private AppFolderInstaller Installer() =>
        new(_downloader, new FrameworkZip(), new FrameworkTarGz(), _console, new SetupOptions());

    private InstallLayout WindowsLayout()
    {
        var root = Path.Combine(_temp.Path, "Sholto");
        var app = Path.Combine(root, "app");
        return new InstallLayout(root, app, Path.Combine(root, ".version"), Path.Combine(app, "Sholto.exe"),
            Path.Combine(app, "sholto-setup.exe"), ReplaceWholeAppDir: true);
    }

    private InstallLayout LinuxLayout()
    {
        var root = Path.Combine(_temp.Path, "sholto");
        return new InstallLayout(root, root, Path.Combine(root, ".version"), Path.Combine(root, "Sholto"),
            Path.Combine(root, "sholto-setup"), ReplaceWholeAppDir: false);
    }

    private static readonly ReleaseAsset WindowsAsset =
        new("v1.5.0", new Uri("https://example.test/v1.5.0/sholto-windows-x64.zip"));

    private static readonly ReleaseAsset LinuxAsset =
        new("v1.5.0", new Uri("https://example.test/v1.5.0/sholto-linux-x64.tar.gz"));

    private static byte[] Zip(params (string Name, string Text)[] entries)
    {
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(text);
            }
        }

        return memory.ToArray();
    }

    private static byte[] TarGz(UnixFileMode mode, params (string Name, string Text)[] entries)
    {
        using var memory = new MemoryStream();
        using (var gzip = new GZipStream(memory, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gzip))
        {
            foreach (var (name, text) in entries)
            {
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                {
                    Mode = mode,
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes(text)),
                });
            }
        }

        return memory.ToArray();
    }

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private static string[] Leftovers(string root) =>
        Directory.EnumerateFileSystemEntries(root)
            .Select(Path.GetFileName)
            .Where(name => name!.StartsWith("app-new-", StringComparison.Ordinal) || name.StartsWith("app-old-", StringComparison.Ordinal))
            .Select(name => name!)
            .ToArray();

    [Fact]
    public async Task Windows_swaps_the_app_folder_and_keeps_its_neighbours()
    {
        var layout = WindowsLayout();
        Write(Path.Combine(layout.AppDir, "Sholto.exe"), "old");
        Write(Path.Combine(layout.AppDir, "stale.dll"), "old");
        Write(Path.Combine(layout.Root, "library.db"), "mine");
        _downloader.Archive = Zip(("Sholto.exe", "new"), ("sholto-setup.exe", "new"), ("models/beat.sbm", "new"));

        Assert.True(await Installer().InstallAsync(WindowsAsset, layout, CancellationToken.None));

        Assert.Equal("new", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("new", File.ReadAllText(Path.Combine(layout.AppDir, "models", "beat.sbm")));
        Assert.False(File.Exists(Path.Combine(layout.AppDir, "stale.dll")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(layout.Root, "library.db")));
        Assert.Empty(Leftovers(layout.Root));
        Assert.False(File.Exists(_downloader.Destination));
        Assert.EndsWith(".zip", _downloader.Destination, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Windows_installs_into_a_fresh_folder()
    {
        var layout = WindowsLayout();
        _downloader.Archive = Zip(("Sholto.exe", "new"));

        Assert.True(await Installer().InstallAsync(WindowsAsset, layout, CancellationToken.None));

        Assert.Equal("new", File.ReadAllText(layout.AppExecutable));
        Assert.Empty(Leftovers(layout.Root));
    }

    [Fact]
    public async Task Linux_unpacks_over_and_keeps_other_files()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        Write(Path.Combine(layout.Root, "models", "beat.sbm"), "old");
        Write(Path.Combine(layout.Root, "notes.txt"), "mine");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite,
            ("Sholto", "new"), ("models/beat.sbm", "new"), ("sholto-stems", "new"));

        Assert.True(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.Equal("new", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("new", File.ReadAllText(Path.Combine(layout.Root, "models", "beat.sbm")));
        Assert.Equal("mine", File.ReadAllText(Path.Combine(layout.Root, "notes.txt")));
        Assert.Empty(Leftovers(layout.Root));
        Assert.False(File.Exists(_downloader.Destination));
        Assert.EndsWith(".tar.gz", _downloader.Destination, StringComparison.Ordinal);
    }

    [LinuxOnlyFact("POSIX rename semantics and file modes")]
    [SupportedOSPlatform("linux")]
    public async Task Linux_replaces_files_by_rename_and_restores_the_execute_bit()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite,
            ("Sholto", "new"), ("sholto-stems", "new"), ("sholto-setup", "new"), ("README.md", "new"));

        // A running program holds its file open: a rename leaves it its bytes, a copy over would not.
        using (var running = new FileStream(layout.AppExecutable, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            Assert.True(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));
            using var reader = new StreamReader(running);
            Assert.Equal("old", reader.ReadToEnd());
        }

        Assert.Equal("new", File.ReadAllText(layout.AppExecutable));
        foreach (var name in new[] { "Sholto", "sholto-stems", "sholto-setup" })
            Assert.True(File.GetUnixFileMode(Path.Combine(layout.Root, name)).HasFlag(UnixFileMode.UserExecute), name);
        Assert.False(File.GetUnixFileMode(Path.Combine(layout.Root, "README.md")).HasFlag(UnixFileMode.UserExecute));
    }

    [Fact]
    public async Task Linux_removes_the_retired_scripts()
    {
        var layout = LinuxLayout();
        Write(Path.Combine(layout.Root, "install-deps.sh"), "old pins");
        Write(Path.Combine(layout.Root, "sholto-deps.sh"), "old pins");
        Write(Path.Combine(layout.Root, "get-sholto.sh"), "old");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("Sholto", "new"));

        Assert.True(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.False(File.Exists(Path.Combine(layout.Root, "install-deps.sh")));
        Assert.False(File.Exists(Path.Combine(layout.Root, "sholto-deps.sh")));
        Assert.False(File.Exists(Path.Combine(layout.Root, "get-sholto.sh")));
    }

    [Fact]
    public async Task An_archive_without_Sholto_is_refused()
    {
        var layout = WindowsLayout();
        Write(layout.AppExecutable, "old");
        File.WriteAllText(Path.Combine(layout.Root, ".version"), "v1.4.2\n");
        _downloader.Archive = Zip(("nested/Sholto.exe", "new"));

        Assert.False(await Installer().InstallAsync(WindowsAsset, layout, CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("v1.4.2\n", File.ReadAllText(layout.VersionFile));
        Assert.Contains("warn: the release archive has no Sholto at its root", _console.Lines);
        Assert.Empty(Leftovers(layout.Root));
    }

    [Fact]
    public async Task A_broken_archive_is_refused()
    {
        var layout = LinuxLayout();
        Write(layout.AppExecutable, "old");
        _downloader.Archive = Encoding.UTF8.GetBytes("not a tarball");

        Assert.False(await Installer().InstallAsync(LinuxAsset, layout, CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(layout.AppExecutable));
        Assert.Contains(_console.Lines, line => line.StartsWith("warn: the release archive could not be unpacked", StringComparison.Ordinal));
        Assert.Empty(Leftovers(layout.Root));
    }

    [Fact]
    public async Task The_version_file_is_removed_before_the_swap()
    {
        var windows = WindowsLayout();
        Write(windows.VersionFile, "v1.4.2");
        _downloader.Archive = Zip(("Sholto.exe", "new"));
        Assert.True(await Installer().InstallAsync(WindowsAsset, windows, CancellationToken.None));
        Assert.False(File.Exists(windows.VersionFile));

        var linux = LinuxLayout();
        Write(linux.VersionFile, "v1.4.2");
        _downloader.Archive = TarGz(UnixFileMode.UserRead | UnixFileMode.UserWrite, ("Sholto", "new"));
        Assert.True(await Installer().InstallAsync(LinuxAsset, linux, CancellationToken.None));
        Assert.False(File.Exists(linux.VersionFile));
    }

    [Fact]
    public async Task A_failed_download_touches_nothing()
    {
        var layout = WindowsLayout();
        Write(layout.AppExecutable, "old");
        Write(layout.VersionFile, "v1.4.2");
        _downloader.Archive = null;

        Assert.False(await Installer().InstallAsync(WindowsAsset, layout, CancellationToken.None));

        Assert.Equal("old", File.ReadAllText(layout.AppExecutable));
        Assert.Equal("v1.4.2", File.ReadAllText(layout.VersionFile));
        Assert.Empty(Leftovers(layout.Root));
        Assert.Contains("warn: could not download v1.5.0 - nothing was changed", _console.Lines);
    }
}
