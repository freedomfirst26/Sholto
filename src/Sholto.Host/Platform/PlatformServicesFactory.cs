using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scheduling;
using Sholto.App.ExternalTools;
using Sholto.App.ExternalTools.Confinement;
using Sholto.App.SystemResources;
using Sholto.Data;

namespace Sholto.Host.Platform;

/// <summary>The one place an operating system picks its services. Linux keeps its exec wrappers, signals, rtkit and
/// /proc; Windows gets one job-object group (confining and pausing), MMCSS, its own counters and the WASAPI endpoint
/// probe; anything else gets the Null and No services. No constructor here makes a native call, so every platform's
/// set can be built (and tested) on any OS.</summary>
public sealed class PlatformServicesFactory(
    IOptions<AudioPriorityOptions> audioPriority,
    IOptions<BackgroundWorkOptions> backgroundWork,
    Func<string, string?> env,
    ILogFactory logs) : IPlatformServicesFactory
{
    private readonly IOptions<AudioPriorityOptions> _audioPriority = audioPriority;
    private readonly IOptions<BackgroundWorkOptions> _backgroundWork = backgroundWork;
    private readonly Func<string, string?> _env = env;
    private readonly ILogFactory _logs = logs;

    public PlatformServices Create(PlatformKind kind) => kind switch
    {
        PlatformKind.Linux => Linux(),
        PlatformKind.Windows => Windows(),
        _ => Other(),
    };

    private PlatformServices Linux()
    {
        var scheduling = new LinuxThreadScheduling();
        return new PlatformServices(
            scheduling,
            new LinuxBackgroundToolProbe(_env),
            new LinuxProcessTreeSignaller(),
            new NoProcessConfiner(),
            new AudioThreadPromoter(scheduling, new RtkitRealtimeKit(), _audioPriority, _logs.Create("AudioPriority")),
            new ProcResourceSampler("/proc/stat", "/proc/meminfo"),
            new NoEndpointFormatProbe());
    }

    private PlatformServices Windows()
    {
        var scheduling = new WindowsThreadScheduling();
        // One job group both confines each tool as it starts and pauses it while a deck plays.
        var jobs = new JobObjectProcessGroup(new Kernel32JobObjectApi(), _backgroundWork, _logs.Create("Batch"));
        return new PlatformServices(
            scheduling,
            new NoBackgroundToolProbe(),
            jobs,
            jobs,
            new MmcssAudioThreadPromoter(scheduling, new AvrtMmcss(), _audioPriority, _logs.Create("AudioPriority")),
            new WindowsResourceSampler(new Kernel32SystemCounters()),
            new WasapiEndpointFormatProbe(new ChannelMaskReader()));
    }

    private PlatformServices Other()
    {
        var scheduling = new NullThreadScheduling();
        return new PlatformServices(
            scheduling,
            new NoBackgroundToolProbe(),
            new NullProcessTreeSignaller(),
            new NoProcessConfiner(),
            new AudioThreadPromoter(scheduling, new NullRealtimeKit(), _audioPriority, _logs.Create("AudioPriority")),
            new NullResourceSampler(),
            new NoEndpointFormatProbe());
    }
}
