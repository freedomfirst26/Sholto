using Sholto.TestSupport.Platform;

namespace Sholto.App.ExternalTools.Tests;

public class ExternalToolOptionsTests
{
    private readonly IExternalToolOptionsFactory _optionsFactory = new ExternalToolOptionsFactory(new ExternalToolCatalog());

    [LinuxOnlyFact("Linux() joins ~/.local/bin with Path.Combine, which uses '\\' on Windows, so the '/.local/bin' check only holds on Linux.")]
    public void ForCurrentPlatform_returns_Linux_options_on_Linux()
    {
        // This suite only needs to run on Linux (per CLAUDE.md); assert Linux()
        // directly and separately assert ForCurrentPlatform delegates correctly
        // without requiring the test itself to run on Windows.
        var linux = _optionsFactory.Linux();
        Assert.Equal("", linux.ExecutableSuffix);
        Assert.Contains(linux.SearchDirectories, d => d.EndsWith("/.local/bin"));
        Assert.Contains("/usr/local/bin", linux.SearchDirectories);
        Assert.Contains("/usr/bin", linux.SearchDirectories);

        if (!OperatingSystem.IsWindows())
        {
            var current = _optionsFactory.ForCurrentPlatform();
            Assert.Equal(linux.ExecutableSuffix, current.ExecutableSuffix);
            Assert.Equal(linux.SearchDirectories, current.SearchDirectories);
        }
    }

    [Fact]
    public void Windows_options_append_dot_exe_and_search_windows_dirs()
    {
        // A Windows-shaped options object, built and exercised without needing to
        // actually run on Windows.
        var windows = _optionsFactory.Windows();
        Assert.Equal(".exe", windows.ExecutableSuffix);
        Assert.NotEmpty(windows.SearchDirectories);
        Assert.All(windows.SearchDirectories, d => Assert.DoesNotContain("/usr/", d));

        var finder = new ExternalToolFinder(
            windows, windows.SearchDirectories, pathEnv: null);
        var dir = windows.SearchDirectories[0];
        Directory.CreateDirectory(dir);
        var fake = Path.Combine(dir, "sholto-stems.exe");
        try
        {
            File.WriteAllText(fake, "fake");
            var found = finder.Locate("sholto-stems");
            Assert.Equal(fake, found);
        }
        finally
        {
            File.Delete(fake);
        }
    }

    [Fact]
    public void Defaults_carry_every_tool_name()
    {
        // The old MadmomName/StemWorkerName/FfmpegName scalars (and
        // the model dir) are gone from ExternalToolOptions — the tool list is
        // now a single collection, and the stem model dir moved to
        // StemWorkerTool.ModelDir (an adapter-owned output-layout fact, not a
        // machine fact this type should carry). The list itself now comes from
        // ExternalToolCatalog.
        var options = _optionsFactory.Linux();
        Assert.Equal(new ExternalToolCatalog().All, options.Tools);
    }

    [Fact]
    public void Linux_setup_command_runs_from_the_sholto_folder() =>
        Assert.Equal("./sholto-setup", _optionsFactory.Linux().SetupCommand);

    [Fact]
    public void Windows_setup_command_is_the_exe() =>
        Assert.Equal(".\\sholto-setup.exe", _optionsFactory.Windows().SetupCommand);

    [Fact]
    public void Environment_overrides_keep_the_setup_command()
    {
        var before = Environment.GetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable);
        Environment.SetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable, Path.GetTempPath());
        try
        {
            var options = _optionsFactory.FromEnvironment();
            Assert.Equal(Path.GetTempPath(), options.CacheRoot);
            Assert.Equal(_optionsFactory.ForCurrentPlatform().SetupCommand, options.SetupCommand);
            Assert.NotEqual("", options.SetupCommand);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable, before);
        }
    }
}
