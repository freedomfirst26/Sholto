using Sholto.App.GpuPack;

namespace Sholto.App.Setup;

/// <summary>One parsed sholto-setup command line.</summary>
/// <param name="Verb">What to do.</param>
/// <param name="Dir">The install folder from <c>--dir</c> (or <c>SHOLTO_DIR</c>); null = the OS default.</param>
/// <param name="Tag">The release tag from <c>--tag</c>; null = the latest release.</param>
/// <param name="AssumeYes"><c>--yes</c>: never ask; take the default answer.</param>
/// <param name="NoGpu"><c>--no-gpu</c>: skip the GPU pack.</param>
/// <param name="NoStems"><c>--no-stems</c>: skip the stem worker's self-test step.</param>
/// <param name="NoRun"><c>--no-run</c>: do not launch Sholto at the end.</param>
/// <param name="PinsOs">For <see cref="SetupVerb.CheckPins"/>: the OS whose pins to check; null = this OS.</param>
public sealed record SetupRequest(SetupVerb Verb, string? Dir, string? Tag, bool AssumeYes, bool NoGpu,
    bool NoStems, bool NoRun, GpuPackOs? PinsOs);
