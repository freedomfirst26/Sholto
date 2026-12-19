using Sholto.App.Analysis.ToolBoundary;
using Sholto.Data;

namespace Sholto.App.ExternalTools.Tests;

/// <summary><see cref="ToolSet.Check"/>: what the boot probe reports for each catalog tool.</summary>
public class ToolSetCheckTests
{
    private readonly ExternalToolCatalog _catalog = new();
    private readonly IExternalToolOptionsFactory _optionsFactory;

    public ToolSetCheckTests() => _optionsFactory = new ExternalToolOptionsFactory(_catalog);

    private ToolSet ToolSetWith(ExternalToolOptions options) =>
        new(options, new ExternalToolRunner(new ToolOutcomeFactory()), _catalog,
            new ExternalToolFinder(options, [], pathEnv: null));

    private ExternalToolOptions Options(string setupCommand) => new()
    {
        SearchDirectories = [],
        ExecutableSuffix = "",
        CacheRoot = Path.GetTempPath(),
        Tools = _catalog.All,
        SetupCommand = setupCommand,
    };

    [Fact]
    public void Check_gives_each_tool_the_setup_command()
    {
        var check = ToolSetWith(Options(_optionsFactory.Linux().SetupCommand)).Check();

        Assert.Equal([ToolCapabilities.Stems, ToolCapabilities.Transcode], check.Tools.Select(t => t.Capability));
        Assert.All(check.Tools, t => Assert.Equal("./sholto-setup", t.InstallCommand));
    }

    [Fact]
    public void Check_gives_no_install_command_when_the_setup_command_is_empty()
    {
        var check = ToolSetWith(Options("")).Check();

        Assert.NotEmpty(check.Tools);
        Assert.All(check.Tools, t => Assert.Null(t.InstallCommand));
    }
}
