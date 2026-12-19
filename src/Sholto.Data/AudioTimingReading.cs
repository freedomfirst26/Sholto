namespace Sholto.Data;

/// <summary>The answer to <see cref="GetAudioTiming"/>: the audio callback's timing since the output device opened. Percentiles are
/// to the nearest quarter millisecond.</summary>
/// <param name="Available">False when no output device is open or timing is switched off; every other field is then zero.</param>
/// <param name="Callbacks">Audio callbacks counted.</param>
/// <param name="DeadlineMs">The buffer period a callback has to finish within, in milliseconds.</param>
/// <param name="OverDeadline">Callbacks that took longer than <paramref name="DeadlineMs"/>.</param>
/// <param name="P50Ms">Half of the callbacks finished within this long.</param>
/// <param name="P99Ms">99% of the callbacks finished within this long.</param>
/// <param name="P999Ms">99.9% of the callbacks finished within this long.</param>
/// <param name="MaxMs">The slowest callback.</param>
/// <param name="LateWakeups">Callbacks that started later than the allowed number of buffers after the one before.</param>
/// <param name="GapP99Ms">99% of the gaps between one callback's start and the next were within this long.</param>
/// <param name="GapMaxMs">The longest gap between two callback starts.</param>
public readonly record struct AudioTimingReading(bool Available, long Callbacks, double DeadlineMs, long OverDeadline,
    double P50Ms, double P99Ms, double P999Ms, double MaxMs, long LateWakeups, double GapP99Ms, double GapMaxMs);
