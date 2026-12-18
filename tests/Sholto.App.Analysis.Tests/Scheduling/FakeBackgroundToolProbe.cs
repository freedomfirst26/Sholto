using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

/// <summary>A machine with exactly the helpers the test names.</summary>
internal sealed class FakeBackgroundToolProbe(bool scope, params string[] programs) : IBackgroundToolProbe
{
    public bool Has(string program) => programs.Contains(program);
    public bool CanRunUserScope() => scope;
}
