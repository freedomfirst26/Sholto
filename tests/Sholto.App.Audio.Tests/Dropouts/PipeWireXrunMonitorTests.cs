using Microsoft.Extensions.Options;
using Sholto.App.Audio.Dropouts;
using Sholto.Data;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Audio.Tests.Dropouts;

public class PipeWireXrunMonitorTests
{
    private const string Header = "S   ID  QUANT   RATE    WAIT    BUSY   W/Q   B/Q  ERR FORMAT           NAME ";

    private readonly RecordingDropoutReporter _reporter = new();
    private readonly StepTimeProvider _time = new();
    private readonly PipeWireXrunMonitor _monitor;
    private OwnStream? _located = new(158, "flx4");

    public PipeWireXrunMonitorTests() =>
        _monitor = new PipeWireXrunMonitor(new NoFeed(), new PwTopRowFactory(), new FakeLocator(this), _reporter, _time,
            Options.Create(new DropoutOptions()), new RecordingLog("Dropout"));

    private static string Driver(int errors) => $"R   39    128  48000  66.1us   6.9us  0.02  0.00  {errors}    S32LE 2 48000 speakers";
    private static string Sink(int errors) => $"R   41      0      0  21.0us  12.6us  0.01  0.00  {errors}    S24LE 4 48000  + flx4";
    private static string Stream(int errors) => $"R  158    240  48000  21.4us   8.6us  0.01  0.00  {errors}    S24LE 4 48000  + Sholto";

    private void Block(int driver, int sink, int stream)
    {
        foreach (var line in new[] { Header, Driver(driver), Sink(sink), Stream(stream) }) _monitor.OnLine(line);
    }

    [Fact]
    public void The_first_reading_is_a_baseline_not_a_dropout()
    {
        Block(100, 50, 30);
        Block(100, 50, 30); // closes the first block
        Block(100, 50, 30);

        Assert.Empty(_reporter.Reports);
    }

    [Fact]
    public void An_increase_on_the_stream_alone_is_logged_not_shown()
    {
        Block(100, 50, 30);
        Block(100, 50, 30);
        Block(100, 50, 33);
        Block(100, 50, 33);

        Assert.Empty(_reporter.Reports);
    }

    [Fact]
    public void An_increase_on_the_stream_alone_is_shown_when_the_option_is_on()
    {
        var monitor = new PipeWireXrunMonitor(new NoFeed(), new PwTopRowFactory(), new FakeLocator(this), _reporter, _time,
            Options.Create(new DropoutOptions { ShowStreamXruns = true }), new RecordingLog("Dropout"));
        foreach (var (d, s, st) in new[] { (100, 50, 30), (100, 50, 30), (100, 50, 33), (100, 50, 33) })
            foreach (var line in new[] { Header, Driver(d), Sink(s), Stream(st) }) monitor.OnLine(line);

        var report = Assert.Single(_reporter.Reports);
        Assert.Equal((DropoutSource.StreamXrun, 3), (report.Source, report.Count));
    }

    [Fact]
    public void Stream_and_device_increases_in_one_block_are_one_dropout()
    {
        Block(100, 50, 30);
        Block(100, 50, 30);
        Block(101, 51, 40);
        Block(101, 51, 40);

        var report = Assert.Single(_reporter.Reports);
        Assert.Equal((DropoutSource.SinkXrun, 2), (report.Source, report.Count));
    }

    [Fact]
    public void An_increase_on_the_driver_or_the_target_device_is_a_sink_xrun()
    {
        Block(100, 50, 30);
        Block(100, 50, 30);
        Block(102, 51, 30);
        Block(102, 51, 30);

        var report = Assert.Single(_reporter.Reports);
        Assert.Equal((DropoutSource.SinkXrun, 3), (report.Source, report.Count));
    }

    [Fact]
    public void A_counter_that_goes_back_down_is_a_restart_not_a_dropout()
    {
        Block(100, 50, 30);
        Block(100, 50, 30);
        Block(100, 50, 2);
        Block(100, 50, 2);

        Assert.Empty(_reporter.Reports);
    }

    [Fact]
    public void Nothing_is_watched_until_the_stream_is_found()
    {
        _located = null;
        Block(100, 50, 30);
        Block(100, 50, 40);
        Block(100, 50, 50);

        Assert.Empty(_reporter.Reports);
    }

    private sealed class NoFeed : IPwTopFeed
    {
        public void Start(Action<string> onLine)
        {
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeLocator(PipeWireXrunMonitorTests owner) : IOwnStreamLocator
    {
        public OwnStream? Locate() => owner._located;
    }
}
