using Sholto.App.GpuPack;
using Sholto.App.Setup.Flow;

namespace Sholto.App.Setup.Tests.Cli;

/// <summary>An <see cref="ISetupFlow"/> that records each call ("install", "deps", "verify &lt;appDir&gt;",
/// "check-pins &lt;os&gt;") and returns <see cref="Exit"/>.</summary>
public sealed class RecordingSetupFlow : ISetupFlow
{
    private readonly List<string> _calls = [];

    public IReadOnlyList<string> Calls => _calls;

    public int Exit { get; set; }

    public Task<int> InstallAsync(SetupRequest request, CancellationToken ct) => Record("install");

    public Task<int> DepsAsync(SetupRequest request, CancellationToken ct) => Record("deps");

    public Task<int> VerifyAsync(SetupRequest request, string appDir, CancellationToken ct) => Record("verify " + appDir);

    public Task<int> CheckPinsAsync(GpuPackOs os, CancellationToken ct) => Record("check-pins " + os);

    private Task<int> Record(string call)
    {
        _calls.Add(call);
        return Task.FromResult(Exit);
    }
}
