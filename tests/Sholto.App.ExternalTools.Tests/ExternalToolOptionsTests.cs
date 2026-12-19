namespace Sholto.App.ExternalTools.Tests;

public class ExternalToolOptionsTests
{
    private readonly IExternalToolOptionsFactory _optionsFactory = new ExternalToolOptionsFactory(new ExternalToolCatalog());

    [Fact]
    public void ForCurrentPlatform_returns_Linux_options_on_Linux()
    {
        var linux = _optionsFactory.Linux();
        Assert.Contains(linux.SearchDirectories, d => d.EndsWith("/.local/bin"));
        Assert.Contains("/usr/local/bin", linux.SearchDirectories);
        Assert.Contains("/usr/bin", linux.SearchDirectories);

        var current = _optionsFactory.ForCurrentPlatform();
        Assert.Equal(linux.SearchDirectories, current.SearchDirectories);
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
}
