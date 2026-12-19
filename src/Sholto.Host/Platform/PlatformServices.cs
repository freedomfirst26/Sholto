using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scheduling;
using Sholto.App.ExternalTools;
using Sholto.App.SystemResources;

namespace Sholto.Host.Platform;

/// <summary>Every service whose implementation depends on the operating system, chosen together by
/// <see cref="IPlatformServicesFactory"/>.</summary>
/// <param name="ThreadScheduling">Thread priority: idle for analysis, the audio thread raised.</param>
/// <param name="ToolProbe">Which exec wrappers (nice, ionice, chrt) can lower a background tool.</param>
/// <param name="TreeSignaller">Pauses and resumes a background tool and its children while a deck plays.</param>
/// <param name="Confiner">Lowers a background tool after it starts (Windows; Linux's wrappers already did it).</param>
/// <param name="AudioPromoter">Raises the audio callback thread's priority.</param>
/// <param name="ResourceSampler">CPU and memory readings for the top bar's resources dot.</param>
/// <param name="EndpointProbe">Reads the controller endpoint's channel layout.</param>
public sealed record PlatformServices(
    IThreadScheduling ThreadScheduling,
    IBackgroundToolProbe ToolProbe,
    IProcessTreeSignaller TreeSignaller,
    IProcessConfiner Confiner,
    IAudioThreadPromoter AudioPromoter,
    IResourceSampler ResourceSampler,
    IEndpointFormatProbe EndpointProbe);
