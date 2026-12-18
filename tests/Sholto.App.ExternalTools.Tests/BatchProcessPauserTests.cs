using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.TestSupport.Logging;

namespace Sholto.App.ExternalTools.Tests;

public class BatchProcessPauserTests
{
    private sealed class RecordingSignaller : IProcessTreeSignaller
    {
        public List<string> Calls { get; } = [];
        public void Stop(int rootPid) { lock (Calls) Calls.Add("stop " + rootPid); }
        public void Continue(int rootPid) { lock (Calls) Calls.Add("cont " + rootPid); }
        public string[] Snapshot() { lock (Calls) return Calls.ToArray(); }
    }

    private static (BatchProcessPauser Pauser, PlaybackActivity Activity, BatchRunContext Batch, RecordingSignaller Signals) Rig(BackgroundWorkOptions? options = null)
    {
        var activity = new PlaybackActivity();
        var batch = new BatchRunContext();
        var signals = new RecordingSignaller();
        var pauser = new BatchProcessPauser(activity, batch, signals, Options.Create(options ?? new BackgroundWorkOptions()), new RecordingLog("test"));
        return (pauser, activity, batch, signals);
    }

    private static void WaitFor(RecordingSignaller signals, int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (signals.Snapshot().Length < count && DateTime.UtcNow < deadline) Thread.Sleep(10);
    }

    [Fact]
    public void A_batch_process_is_stopped_when_a_deck_plays_and_resumed_when_all_stop()
    {
        var (pauser, activity, batch, signals) = Rig();
        using var scope = batch.Enter();
        using var tracking = pauser.Track(100);

        activity.SetDeckPlaying(0, true);
        WaitFor(signals, 1);
        activity.SetDeckPlaying(0, false);
        WaitFor(signals, 2);

        Assert.Equal(["stop 100", "cont 100"], signals.Snapshot());
    }

    [Fact]
    public void A_process_started_while_a_deck_plays_is_stopped_at_once()
    {
        var (pauser, activity, batch, signals) = Rig();
        activity.SetDeckPlaying(1, true);
        using var scope = batch.Enter();
        using var tracking = pauser.Track(7);
        // The pause is applied on a thread-pool thread, so it may land just after Track returns.
        WaitFor(signals, 1);
        Assert.Equal(["stop 7"], signals.Snapshot());
    }

    [Fact]
    public void A_process_outside_a_batch_is_never_touched()
    {
        var (pauser, activity, _, signals) = Rig();
        using var tracking = pauser.Track(5);
        activity.SetDeckPlaying(0, true);
        Thread.Sleep(200);
        Assert.Empty(signals.Snapshot());
    }

    [Fact]
    public void A_disposed_tracking_is_no_longer_signalled()
    {
        var (pauser, activity, batch, signals) = Rig();
        using var scope = batch.Enter();
        pauser.Track(9).Dispose();
        activity.SetDeckPlaying(0, true);
        Thread.Sleep(200);
        Assert.Empty(signals.Snapshot());
    }

    [Fact]
    public void Pausing_off_never_signals()
    {
        var (pauser, activity, batch, signals) = Rig(new BackgroundWorkOptions { PauseBatchWhilePlaying = false });
        using var scope = batch.Enter();
        using var tracking = pauser.Track(3);
        activity.SetDeckPlaying(0, true);
        Thread.Sleep(200);
        Assert.Empty(signals.Snapshot());
    }
}
