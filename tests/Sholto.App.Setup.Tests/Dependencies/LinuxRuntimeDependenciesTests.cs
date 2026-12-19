using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Dependencies;

public sealed class LinuxRuntimeDependenciesTests : IDisposable
{
    private readonly TempFolder _lib = new();
    private readonly RecordingProcessRunner _runner = new();
    private readonly RecordingConsole _console = new();

    public void Dispose() => _lib.Dispose();

    [Fact]
    public void It_updates_then_installs_exactly_the_four_packages()
    {
        Deps(new StubToolFinder().With("apt-get", "/usr/bin/apt-get")).Install();

        Assert.Equal(
            ["sudo apt-get update -q", "sudo apt-get install -y ffmpeg libpulse0 libfontconfig1 libglib2.0-0"],
            _runner.Calls);
    }

    [Fact]
    public void It_links_libpulse_when_only_the_versioned_library_exists()
    {
        File.WriteAllText(Path.Combine(_lib.Path, "libpulse.so.0"), "");

        Deps(new StubToolFinder().With("apt-get", "/usr/bin/apt-get")).Install();

        Assert.Equal($"sudo ln -sf libpulse.so.0 {Path.Combine(_lib.Path, "libpulse.so")}", _runner.Calls[^1]);
    }

    [Fact]
    public void It_leaves_an_existing_libpulse_link_alone()
    {
        File.WriteAllText(Path.Combine(_lib.Path, "libpulse.so.0"), "");
        File.WriteAllText(Path.Combine(_lib.Path, "libpulse.so"), "");

        Deps(new StubToolFinder().With("apt-get", "/usr/bin/apt-get")).Install();

        Assert.DoesNotContain(_runner.Calls, c => c.Contains(" ln ", StringComparison.Ordinal));
    }

    [Fact]
    public void A_missing_library_folder_skips_the_link_silently()
    {
        var options = new SetupOptions { LinuxLibraryDir = Path.Combine(_lib.Path, "absent") };

        new LinuxRuntimeDependencies(_runner, new StubToolFinder().With("apt-get", "/usr/bin/apt-get"), _console, options).Install();

        Assert.Equal(2, _runner.Calls.Count);
        Assert.DoesNotContain(_console.Lines, l => l.Contains("libpulse.so", StringComparison.Ordinal));
    }

    [Fact]
    public void Without_apt_it_names_the_packages_and_runs_no_sudo()
    {
        Deps(new StubToolFinder()).Install();

        Assert.Empty(_runner.Calls);
        Assert.Contains("warn: apt-get not found: install ffmpeg, libpulse0, libfontconfig1 and libglib2.0-0 with your package manager",
            _console.Lines);
    }

    [Fact]
    public void Success_means_ffmpeg_is_findable()
    {
        Assert.False(Deps(new StubToolFinder().With("apt-get", "/usr/bin/apt-get")).Install());

        var found = Deps(new StubToolFinder().With("apt-get", "/usr/bin/apt-get").With("ffmpeg", "/usr/bin/ffmpeg"));
        Assert.True(found.Install());
        Assert.Contains("ok: ffmpeg  (/usr/bin/ffmpeg)", _console.Lines);
    }

    [Fact]
    public void A_failed_apt_run_still_succeeds_when_ffmpeg_is_there()
    {
        _runner.Script("sudo", 100);

        var deps = Deps(new StubToolFinder().With("apt-get", "/usr/bin/apt-get").With("ffmpeg", "/usr/bin/ffmpeg"));

        Assert.True(deps.Install());
        Assert.Contains(_console.Lines, l => l.StartsWith("warn: apt-get install failed", StringComparison.Ordinal));
    }

    private LinuxRuntimeDependencies Deps(StubToolFinder finder) =>
        new(_runner, finder, _console, new SetupOptions { LinuxLibraryDir = _lib.Path });
}
