using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scheduling;
using Sholto.App.ExternalTools;
using Sholto.App.ExternalTools.Confinement;
using Sholto.App.SystemResources;
using Sholto.Data;
using Sholto.Host.Platform;

namespace Sholto.Host.Tests.Platform;

// Every platform's set is built here on Linux: no constructor in it makes a native call.
public class PlatformServicesFactoryTests
{
    private static PlatformServices Create(PlatformKind kind) =>
        new PlatformServicesFactory(Options.Create(new AudioPriorityOptions()), Options.Create(new BackgroundWorkOptions()),
            _ => null, new ConsoleLogFactory(TextWriter.Null)).Create(kind);

    [Fact]
    public void Windows_promotes_the_audio_thread_with_MMCSS_not_rtkit() =>
        Assert.IsType<MmcssAudioThreadPromoter>(Create(PlatformKind.Windows).AudioPromoter);

    [Fact]
    public void Windows_confines_and_pauses_through_one_job_group()
    {
        var s = Create(PlatformKind.Windows);
        Assert.IsType<JobObjectProcessGroup>(s.Confiner);
        Assert.Same(s.Confiner, s.TreeSignaller);
    }

    [Fact]
    public void Windows_reads_its_own_scheduling_counters_and_endpoints()
    {
        var s = Create(PlatformKind.Windows);
        Assert.IsType<WindowsThreadScheduling>(s.ThreadScheduling);
        Assert.IsType<WindowsResourceSampler>(s.ResourceSampler);
        Assert.IsType<WasapiEndpointFormatProbe>(s.EndpointProbe);
    }

    [Fact]
    public void Linux_keeps_todays_services()
    {
        var s = Create(PlatformKind.Linux);
        Assert.IsType<LinuxThreadScheduling>(s.ThreadScheduling);
        Assert.IsType<AudioThreadPromoter>(s.AudioPromoter);
        Assert.IsType<LinuxProcessTreeSignaller>(s.TreeSignaller);
        Assert.IsType<NoProcessConfiner>(s.Confiner);
        Assert.IsType<ProcResourceSampler>(s.ResourceSampler);
        Assert.IsType<NoEndpointFormatProbe>(s.EndpointProbe);
    }

    [Fact]
    public void Other_platforms_get_the_null_services()
    {
        var s = Create(PlatformKind.Other);
        Assert.IsType<NullThreadScheduling>(s.ThreadScheduling);
        Assert.IsType<NullProcessTreeSignaller>(s.TreeSignaller);
        Assert.IsType<NoProcessConfiner>(s.Confiner);
        Assert.IsType<NullResourceSampler>(s.ResourceSampler);
    }
}
