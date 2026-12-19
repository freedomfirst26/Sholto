using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.Data;

namespace Sholto.App.ExternalTools.Confinement;

/// <summary>Windows background confinement and pausing in one: each confined tool gets its own job object at idle
/// priority with a minimal CPU weight, so it and every child it starts (the stem worker's ffmpeg) yield to the decks.
/// <see cref="Stop"/> swaps the job's weight for a hard CPU cap of a few cycles in 10,000, standing in for SIGSTOP,
/// and <see cref="Continue"/> swaps it back. Closing the job (disposing the confinement) kills what is left in it.
/// One lock guards the pid-to-job map and every call that uses a job handle, so no handle is used after it is closed.
/// A native failure leaves the tool at normal priority and is logged once per kind.</summary>
public sealed class JobObjectProcessGroup(IJobObjectApi api, IOptions<BackgroundWorkOptions> options, ILog log)
    : IProcessConfiner, IProcessTreeSignaller
{
    private readonly IJobObjectApi _api = api;
    private readonly ILog _log = log;
    private readonly bool _enabled = options.Value.Enabled;
    private readonly int _weight = options.Value.JobCpuWeight;
    private readonly int _pausedRate = options.Value.PausedJobCpuRate;
    private readonly object _gate = new();
    private readonly Dictionary<int, nint> _jobs = [];
    private readonly HashSet<string> _loggedFailures = [];
    private readonly IDisposable _noConfinement = new NoConfinement();

    public IDisposable Confine(Process process)
    {
        if (!_enabled) return _noConfinement;
        lock (_gate)
        {
            var job = _api.Create();
            if (job == 0) return Failed("create", process);
            if (!_api.LimitToIdlePriority(job)) return Failed("limit", process, job);
            _api.SetCpuWeight(job, _weight);
            if (!_api.Assign(job, process)) return Failed("assign", process, job);
            var pid = process.Id;
            _jobs[pid] = job;
            return new Confinement(this, pid, job);
        }
    }

    public void Stop(int rootPid)
    {
        lock (_gate)
            if (_jobs.TryGetValue(rootPid, out var job)) _api.SetCpuHardCap(job, _pausedRate);
    }

    public void Continue(int rootPid)
    {
        lock (_gate)
            if (_jobs.TryGetValue(rootPid, out var job)) _api.SetCpuWeight(job, _weight);
    }

    private void Release(int pid, nint job)
    {
        lock (_gate)
        {
            if (_jobs.TryGetValue(pid, out var mapped) && mapped == job) _jobs.Remove(pid);
            _api.Close(job);
        }
    }

    /// <summary>Called under the lock: reads the error before <see cref="IJobObjectApi.Close"/> can overwrite it.</summary>
    private IDisposable Failed(string kind, Process process, nint job = 0)
    {
        var error = _api.LastError();
        if (job != 0) _api.Close(job);
        if (_loggedFailures.Add(kind))
            _log.Write(LogLevel.Warn,
                $"could not {kind} a job object for {ProcessNameOf(process)} (error {error}); it runs at normal priority");
        return _noConfinement;
    }

    private string ProcessNameOf(Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException)
        {
            return "an exited process";
        }
    }

    private sealed class Confinement(JobObjectProcessGroup group, int pid, nint job) : IDisposable
    {
        private readonly JobObjectProcessGroup _group = group;
        private readonly int _pid = pid;
        private readonly nint _job = job;
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) _group.Release(_pid, _job);
        }
    }

    private sealed class NoConfinement : IDisposable
    {
        public void Dispose() { }
    }
}
