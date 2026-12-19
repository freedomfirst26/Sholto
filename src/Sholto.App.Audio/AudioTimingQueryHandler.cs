using Sholto.Data;

namespace Sholto.App.Audio;

/// <summary>Answers <see cref="GetAudioTiming"/> from the open device's timing: percentiles of the callback time, the callbacks over
/// the deadline and the late wake-ups.</summary>
public sealed class AudioTimingQueryHandler(IAudioTimingSource source) : IQueryHandler<GetAudioTiming, AudioTimingReading>
{
    private readonly IAudioTimingSource _source = source;

    public AudioTimingReading Handle(in GetAudioTiming query)
    {
        if (_source.Read() is not { } summary) return default;
        return new AudioTimingReading(true, summary.Callbacks, summary.DeadlineMs, summary.OverDeadline,
            summary.Duration.P50Ms, summary.Duration.P99Ms, summary.Duration.P999Ms, summary.Duration.MaxMs,
            summary.LateCallbacks, summary.Gaps.P99Ms, summary.Gaps.MaxMs);
    }
}
