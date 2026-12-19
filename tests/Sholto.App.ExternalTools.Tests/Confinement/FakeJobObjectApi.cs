using System.Diagnostics;
using Sholto.App.ExternalTools.Confinement;

namespace Sholto.App.ExternalTools.Tests.Confinement;

/// <summary>A job-object API that touches no process: it hands out job handle 42, records each call as a string
/// and fails <see cref="Create"/> or <see cref="Assign"/> when told to.</summary>
public sealed class FakeJobObjectApi : IJobObjectApi
{
    public const nint Job = 42;

    private readonly List<string> _calls = [];

    public bool FailCreate { get; set; }

    public bool FailAssign { get; set; }

    public IReadOnlyList<string> Calls => _calls;

    public nint Create()
    {
        _calls.Add("create");
        return FailCreate ? 0 : Job;
    }

    public bool LimitToIdlePriority(nint job)
    {
        _calls.Add($"idle:{job}");
        return true;
    }

    public bool SetCpuWeight(nint job, int weight)
    {
        _calls.Add($"weight:{job}:{weight}");
        return true;
    }

    public bool SetCpuHardCap(nint job, int rate)
    {
        _calls.Add($"cap:{job}:{rate}");
        return true;
    }

    public bool Assign(nint job, Process process)
    {
        _calls.Add($"assign:{job}:{process.Id}");
        return !FailAssign;
    }

    public void Close(nint job) => _calls.Add($"close:{job}");

    public int LastError() => 5;
}
