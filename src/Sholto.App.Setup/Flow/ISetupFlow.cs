using Sholto.App.GpuPack;

namespace Sholto.App.Setup.Flow;

/// <summary>The one sequence sholto-setup runs, the same on Linux and Windows; only the leaf steps differ.
/// Each method returns a <see cref="SetupExitCodes"/> value.</summary>
public interface ISetupFlow
{
    /// <summary>Finds the release, installs it (unless current), installs the tools, writes the app-menu entry, records
    /// the version only when the tools are ready, and launches Sholto.</summary>
    Task<int> InstallAsync(SetupRequest request, CancellationToken ct);

    /// <summary>Installs the runtime tools, the GPU pack and offers the real-time group. Fails only when the runtime
    /// tools fail.</summary>
    Task<int> DepsAsync(SetupRequest request, CancellationToken ct);

    /// <summary>Runs the stem self-test against the Sholto in <paramref name="appDir"/>, then reports real-time audio
    /// and the GPU pack.</summary>
    Task<int> VerifyAsync(SetupRequest request, string appDir, CancellationToken ct);

    /// <summary>Downloads and checks every GPU pack pin for <paramref name="os"/>.</summary>
    Task<int> CheckPinsAsync(GpuPackOs os, CancellationToken ct);
}
