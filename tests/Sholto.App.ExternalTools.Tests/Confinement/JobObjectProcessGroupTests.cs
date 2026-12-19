using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.ExternalTools.Confinement;
using Sholto.TestSupport.Platform;

namespace Sholto.App.ExternalTools.Tests.Confinement;

public class JobObjectProcessGroupTests
{
    private readonly FakeJobObjectApi _api = new();
    private readonly RecordingLog _log = new("Batch");
    private readonly Process _self = Process.GetCurrentProcess();

    private JobObjectProcessGroup Group() => new(_api, Options.Create(new BackgroundWorkOptions()), _log);

    [Fact]
    public void Confine_puts_the_process_in_an_idle_weight_1_job()
    {
        using (Group().Confine(_self))
            Assert.Equal(["create", "idle:42", "weight:42:1", $"assign:42:{_self.Id}"], _api.Calls);
    }

    [Fact]
    public void Stop_caps_the_job_and_Continue_restores_the_weight()
    {
        var group = Group();
        using var confinement = group.Confine(_self);

        group.Stop(_self.Id);
        Assert.Equal("cap:42:1", _api.Calls[^1]);

        group.Continue(_self.Id);
        Assert.Equal("weight:42:1", _api.Calls[^1]);
    }

    [Fact]
    public void Stop_and_Continue_ignore_an_unknown_pid()
    {
        var group = Group();
        group.Stop(_self.Id);
        group.Continue(_self.Id);
        Assert.Empty(_api.Calls);
    }

    [Fact]
    public void Releasing_the_confinement_closes_the_job_and_forgets_the_pid()
    {
        var group = Group();
        var confinement = group.Confine(_self);

        confinement.Dispose();
        Assert.Equal("close:42", _api.Calls[^1]);

        var count = _api.Calls.Count;
        group.Stop(_self.Id);
        Assert.Equal(count, _api.Calls.Count);
    }

    [Fact]
    public void A_failed_assign_closes_the_job_and_logs_once()
    {
        _api.FailAssign = true;
        var group = Group();

        using (group.Confine(_self)) Assert.Equal("close:42", _api.Calls[^1]);
        using (group.Confine(_self)) Assert.Equal("close:42", _api.Calls[^1]);

        var line = Assert.Single(_log.Lines);
        Assert.Contains("could not", line.Message);
        Assert.Equal(2, _api.Calls.Count(c => c == "close:42"));
    }

    [Fact]
    public void A_failed_create_returns_a_harmless_confinement()
    {
        _api.FailCreate = true;
        var confinement = Group().Confine(_self);
        confinement.Dispose();
        Assert.Equal(["create"], _api.Calls);
    }

    [WindowsOnlyFact("job objects")]
    public void A_confined_child_runs_at_idle_priority_and_dies_with_its_job()
    {
        using var child = Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1 >nul")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        })!;
        var group = new JobObjectProcessGroup(new Kernel32JobObjectApi(),
            Options.Create(new BackgroundWorkOptions()), _log);
        try
        {
            var confinement = group.Confine(child);
            Assert.Equal(ProcessPriorityClass.Idle, child.PriorityClass);
            confinement.Dispose();
            Assert.True(child.WaitForExit(5000));
        }
        finally
        {
            if (!child.HasExited) child.Kill(entireProcessTree: true);
        }
    }
}
