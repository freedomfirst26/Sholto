using Sholto.Data;

namespace Sholto.App.ExternalTools.Tests;

/// <summary>The boot-time tool probe as the event the interfaces are told.</summary>
public class SystemCheckTests
{
    private ToolPresence BeatModel(bool present) =>
        new("beat-model", ToolCapabilities.Beats, true, present ? "/models/beat-this-final0.sbm" : null, "just beat-model");

    private ToolPresence StemTool(bool present) =>
        new(ExternalToolNames.StemWorker, ToolCapabilities.Stems, false, present ? "/usr/bin/sholto-stems" : null);

    [Fact]
    public void ToReported_carries_every_field_the_beat_model_install_command_and_the_degraded_health()
    {
        var check = new SystemCheck([BeatModel(true), StemTool(false)]);

        var reported = check.ToReported();

        Assert.Equal(SystemHealth.Degraded, reported.Health);
        Assert.Equal(
            [
                new ToolStatus("beat-model", ToolCapabilities.Beats, true, "/models/beat-this-final0.sbm", "just beat-model"),
                new ToolStatus(ExternalToolNames.StemWorker, ToolCapabilities.Stems, false, null, null),
            ],
            reported.Tools);
    }

    [Fact]
    public void A_missing_beat_model_is_offline_and_names_its_install_command()
    {
        var check = new SystemCheck([BeatModel(false), StemTool(true)]);

        Assert.True(check.AnyRequiredMissing);
        Assert.Equal(SystemHealth.Offline, check.ToReported().Health);
        Assert.Equal("just beat-model", check.ToReported().Tools[0].InstallCommand);
    }

    [Fact]
    public void The_catalog_no_longer_lists_an_external_beat_tool()
    {
        Assert.DoesNotContain(new ExternalToolCatalog().Descriptors, d => d.Capability == ToolCapabilities.Beats);
    }
}
