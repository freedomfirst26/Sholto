using Sholto.App.Setup.Dependencies;
using Sholto.App.Setup.Paths;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Dependencies;

public class WindowsRuntimeDependenciesTests
{
    private const string Before = "/old";
    private const string After = "/old;/ff/bin";
    private const string Ffmpeg = "/ff/bin/ffmpeg.exe";

    private readonly RecordingProcessRunner _runner = new();
    private readonly RecordingConsole _console = new();
    private readonly FakeLocator _locator = new();
    private readonly FakeUserPath _userPath = new();
    private readonly FakeEnvironmentPath _path = new();

    [Fact]
    public void Present_ffmpeg_is_put_on_the_user_path_and_not_reinstalled()
    {
        _locator.Answers[Before] = Ffmpeg;

        Assert.True(Dependencies().Install());

        Assert.Empty(_runner.Calls);
        Assert.Equal(["/ff/bin"], _userPath.Added);
        Assert.Contains($"ok: ffmpeg  ({Ffmpeg})", _console.Lines);
    }

    [Fact]
    public void Missing_winget_explains_and_fails()
    {
        _runner.Missing("winget");

        Assert.False(Dependencies().Install());

        Assert.Equal(
        [
            "info: Installing ffmpeg (shared build) with winget...",
            "warn: ffmpeg is not installed, and winget (which installs it) is missing.",
            "warn: Install 'App Installer' from the Microsoft Store, then run this again:",
            @"warn:   .\sholto-setup.exe deps",
            "warn: Or install a shared ffmpeg build yourself: https://ffmpeg.org/download.html",
        ], _console.Lines);
        Assert.Empty(_userPath.Added);
    }

    [Fact]
    public void It_installs_with_the_pinned_winget_id()
    {
        _path.AfterWinget = After;
        _locator.Answers[After] = Ffmpeg;

        Assert.True(Dependencies().Install());

        Assert.Equal(["winget install --id Gyan.FFmpeg -e --accept-source-agreements --accept-package-agreements"], _runner.Calls);
        Assert.Equal(["/ff/bin"], _userPath.Added);
        Assert.Contains($"ok: ffmpeg  ({Ffmpeg})", _console.Lines);
    }

    [Fact]
    public void A_failing_winget_still_counts_when_ffmpeg_is_then_found()
    {
        _runner.Script("winget", -1978335189);   // winget's "already installed"
        _path.AfterWinget = After;
        _locator.Answers[After] = Ffmpeg;

        Assert.True(Dependencies().Install());
    }

    [Fact]
    public void Still_missing_after_winget_fails()
    {
        _runner.Script("winget", 1);

        Assert.False(Dependencies().Install());

        Assert.Equal(
        [
            "warn: ffmpeg could not be installed. Install a shared ffmpeg build (https://ffmpeg.org/download.html),",
            "warn: put its bin folder on your PATH, then run this again:",
            @"warn:   .\sholto-setup.exe deps",
        ], _console.Lines.Where(line => line.StartsWith("warn: ", StringComparison.Ordinal)));
        Assert.Empty(_userPath.Added);
    }

    private WindowsRuntimeDependencies Dependencies()
    {
        _path.Runner = _runner;
        return new WindowsRuntimeDependencies(_runner, _locator, _userPath, _path, _console, new SetupOptions());
    }

    private sealed class FakeLocator : IFfmpegLocator
    {
        public Dictionary<string, string> Answers { get; } = new(StringComparer.Ordinal);

        public string? Find(string path) => Answers.GetValueOrDefault(path);
    }

    private sealed class FakeUserPath : IUserPathEditor
    {
        public List<string> Added { get; } = [];

        public bool Add(string folder)
        {
            Added.Add(folder);
            return true;
        }
    }

    /// <summary>The PATH is <see cref="Before"/> until winget has run, then <see cref="AfterWinget"/>.</summary>
    private sealed class FakeEnvironmentPath : IEnvironmentPath
    {
        public RecordingProcessRunner? Runner { get; set; }

        public string AfterWinget { get; set; } = Before;

        public string Current() => Runner is { Calls.Count: > 0 } ? AfterWinget : Before;
    }
}
