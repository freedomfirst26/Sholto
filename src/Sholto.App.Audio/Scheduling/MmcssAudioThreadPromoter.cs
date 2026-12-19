using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.Data;

namespace Sholto.App.Audio.Scheduling;

/// <summary>The Windows promoter: names the audio thread <c>sholto-audio</c> and joins it to the MMCSS task from the options
/// ("Pro Audio"). MMCSS only promotes the calling thread, so the join happens here on the audio thread (one system call,
/// inside the normally silent first callback); only the log line is queued to the thread pool. A refused join (e.g. the
/// MMCSS service is off) is logged once and the thread carries on at normal priority.</summary>
public sealed class MmcssAudioThreadPromoter(
    IThreadScheduling scheduling,
    IMmcss mmcss,
    IOptions<AudioPriorityOptions> options,
    ILog log) : IAudioThreadPromoter
{
    private readonly IThreadScheduling _scheduling = scheduling;
    private readonly IMmcss _mmcss = mmcss;
    private readonly AudioPriorityOptions _options = options.Value;
    private readonly string _task = options.Value.MmcssTask;
    private readonly ILog _log = log;

    public void Announce()
    {
        if (!_options.Enabled) return;
        _scheduling.NameCurrentThread("sholto-audio");
        var join = _mmcss.Join(_task);
        ThreadPool.UnsafeQueueUserWorkItem(_ => Report(join), null);
    }

    private void Report(MmcssJoin join)
    {
        if (join.Joined)
        {
            _log.Info($"audio thread joined MMCSS '{_task}' (task index {join.TaskIndex})");
            return;
        }
        _log.Warn($"audio thread could not join MMCSS '{_task}' (error {join.Error}); it stays at normal priority");
    }
}
