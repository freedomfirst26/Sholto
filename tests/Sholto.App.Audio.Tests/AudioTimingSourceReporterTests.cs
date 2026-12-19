namespace Sholto.App.Audio.Tests;

public class AudioTimingSourceReporterTests
{
    private readonly RecordingTimingReporter _inner = new();
    private readonly AudioTimingSourceReporter _reporter;

    public AudioTimingSourceReporterTests() => _reporter = new AudioTimingSourceReporter(_inner);

    private AudioTimingSummary Summary(long calls) =>
        new(new CallbackTimingSnapshot(1, [calls, 0], 0, 0), new CallbackTimingSnapshot(1, [0, 0], 0, 0), 20);

    [Fact]
    public void Reads_nothing_before_a_device_starts()
    {
        Assert.Null(_reporter.Read());
    }

    [Fact]
    public void Reads_what_the_started_source_returns_and_passes_the_start_on()
    {
        _reporter.Start(() => Summary(7));

        Assert.Equal(7, _reporter.Read()!.Callbacks);
        Assert.Equal(1, _inner.Starts);
    }

    [Fact]
    public void Reads_nothing_again_once_stopped()
    {
        _reporter.Start(() => Summary(7));
        _reporter.Stop();

        Assert.Null(_reporter.Read());
        Assert.Equal(1, _inner.Stops);
    }

    [Fact]
    public void A_source_that_has_timing_off_reads_as_nothing()
    {
        _reporter.Start(() => null);

        Assert.Null(_reporter.Read());
    }

    private sealed class RecordingTimingReporter : IAudioTimingReporter
    {
        public int Starts { get; private set; }
        public int Stops { get; private set; }

        public void Start(Func<AudioTimingSummary?> source) => Starts++;

        public void Stop() => Stops++;
    }
}
