using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.Data;

namespace Sholto.App.Audio.Scheduling;

/// <summary>Names the audio thread <c>sholto-audio</c>, then asks RealtimeKit (from a pool thread, never the audio thread) for
/// real-time priority, falling back to a negative nice value, and logs which one it got. The audio callback blocks every
/// period, so the kernel's real-time CPU limit (set here) is never reached by it.</summary>
public sealed class AudioThreadPromoter(
    IThreadScheduling scheduling,
    IRealtimeKit realtimeKit,
    IOptions<AudioPriorityOptions> options,
    ILog log) : IAudioThreadPromoter
{
    private readonly IThreadScheduling _scheduling = scheduling;
    private readonly IRealtimeKit _realtimeKit = realtimeKit;
    private readonly AudioPriorityOptions _options = options.Value;
    private readonly ILog _log = log;

    public void Announce()
    {
        if (!_options.Enabled) return;
        _scheduling.NameCurrentThread("sholto-audio");
        var threadId = _scheduling.CurrentThreadId();
        if (threadId <= 0) return;
        ThreadPool.UnsafeQueueUserWorkItem(_ => Promote(threadId), null);
    }

    private void Promote(int threadId)
    {
        var processId = Environment.ProcessId;
        _scheduling.SetRtTimeLimit(_options.RtTimeLimitMicroseconds);
        var priority = _realtimeKit.TryMakeRealtime(processId, threadId, _options.RealtimePriority);
        if (priority > 0)
        {
            _log.Info($"audio thread {threadId} is real-time (SCHED_RR priority {priority}, via rtkit)");
            return;
        }
        if (_realtimeKit.TryMakeHighPriority(processId, threadId, _options.FallbackNice, out var nice))
        {
            _log.Warn($"audio thread {threadId}: real-time refused, running at nice {nice} (via rtkit)");
            return;
        }
        _log.Warn($"audio thread {threadId} left at normal priority: rtkit is not available");
    }
}
