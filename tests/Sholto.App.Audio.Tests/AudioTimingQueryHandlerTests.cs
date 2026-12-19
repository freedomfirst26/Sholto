using Sholto.Data;

namespace Sholto.App.Audio.Tests;

public class AudioTimingQueryHandlerTests
{
    [Fact]
    public void No_open_device_answers_not_available()
    {
        var reading = new AudioTimingQueryHandler(new FixedSource(null)).Handle(new GetAudioTiming());

        Assert.False(reading.Available);
        Assert.Equal(0, reading.Callbacks);
    }

    [Fact]
    public void The_reading_carries_percentiles_misses_and_late_wake_ups()
    {
        var summary = new AudioTimingSummary(
            new CallbackTimingSnapshot(1.0, [990, 9, 0, 1, 0], 4, 3.5),
            new CallbackTimingSnapshot(10.0, [0, 0, 998, 1, 1], 3, 41.25),
            20.0);

        var reading = new AudioTimingQueryHandler(new FixedSource(summary)).Handle(new GetAudioTiming());

        Assert.Equal(new AudioTimingReading(true, 1000, 20.0, 4, 1.0, 1.0, 2.0, 3.5, 3, 30.0, 41.25), reading);
    }

    private sealed class FixedSource(AudioTimingSummary? summary) : IAudioTimingSource
    {
        private readonly AudioTimingSummary? _summary = summary;

        public AudioTimingSummary? Read() => _summary;
    }
}
