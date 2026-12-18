using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Scheduling;
using Sholto.Data;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Audio.Tests.Scheduling;

public class AudioThreadPromoterTests
{
    private sealed class FakeScheduling : IThreadScheduling
    {
        public string? Name;
        public long? RtLimit;
        public int CurrentThreadId() => 4321;
        public void NameCurrentThread(string name) => Name = name;
        public bool SetCurrentThreadIdle() => true;
        public bool SetRtTimeLimit(long microseconds) { RtLimit = microseconds; return true; }
    }

    private sealed class FakeRealtimeKit(int realtime, bool highPriority) : IRealtimeKit
    {
        public readonly ManualResetEventSlim Done = new();
        public (int Pid, int Tid, int Priority)? Asked;

        public int TryMakeRealtime(int processId, int threadId, int priority)
        {
            Asked = (processId, threadId, priority);
            if (realtime == 0 && !highPriority) Done.Set();
            return realtime;
        }

        public bool TryMakeHighPriority(int processId, int threadId, int nice, out int granted)
        {
            granted = nice;
            Done.Set();
            return highPriority;
        }
    }

    private static RecordingLog Promote(FakeScheduling scheduling, FakeRealtimeKit kit, AudioPriorityOptions? options = null)
    {
        var log = new RecordingLog("AudioPriority");
        var promoter = new AudioThreadPromoter(scheduling, kit, Options.Create(options ?? new AudioPriorityOptions()), log);
        promoter.Announce();
        return log;
    }

    private static void WaitForLine(RecordingLog log)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (log.Lines.Count == 0 && DateTime.UtcNow < deadline) Thread.Sleep(10);
    }

    [Fact]
    public void Names_the_thread_and_asks_rtkit_for_realtime_with_the_rt_limit_set()
    {
        var scheduling = new FakeScheduling();
        var kit = new FakeRealtimeKit(realtime: 20, highPriority: false);
        var log = Promote(scheduling, kit);
        WaitForLine(log);

        Assert.Equal("sholto-audio", scheduling.Name);
        Assert.Equal(200_000, scheduling.RtLimit);
        Assert.Equal((Environment.ProcessId, 4321, 20), kit.Asked);
        Assert.Contains("real-time", Assert.Single(log.Lines).Message);
    }

    [Fact]
    public void Falls_back_to_nice_when_realtime_is_refused()
    {
        var kit = new FakeRealtimeKit(realtime: 0, highPriority: true);
        var log = Promote(new FakeScheduling(), kit);
        kit.Done.Wait(TimeSpan.FromSeconds(5));
        WaitForLine(log);

        var line = Assert.Single(log.Lines);
        Assert.Equal(LogLevel.Warn, line.Level);
        Assert.Contains("nice -15", line.Message);
    }

    [Fact]
    public void Says_so_when_neither_is_available()
    {
        var kit = new FakeRealtimeKit(realtime: 0, highPriority: false);
        var log = Promote(new FakeScheduling(), kit);
        WaitForLine(log);
        Assert.Contains("normal priority", Assert.Single(log.Lines).Message);
    }

    [Fact]
    public void Disabled_does_nothing()
    {
        var scheduling = new FakeScheduling();
        var kit = new FakeRealtimeKit(20, true);
        var log = Promote(scheduling, kit, new AudioPriorityOptions { Enabled = false });
        Thread.Sleep(200);
        Assert.Null(scheduling.Name);
        Assert.Null(kit.Asked);
        Assert.Empty(log.Lines);
    }
}
