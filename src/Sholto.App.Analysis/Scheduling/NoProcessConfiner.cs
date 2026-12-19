using System.Diagnostics;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Leaves the process as it started: on Linux the exec wrappers from
/// <see cref="BackgroundCommandFactory"/> already lowered it.</summary>
public sealed class NoProcessConfiner : IProcessConfiner
{
    public IDisposable Confine(Process process) => new NoConfinement();

    private sealed class NoConfinement : IDisposable
    {
        public void Dispose() { }
    }
}
