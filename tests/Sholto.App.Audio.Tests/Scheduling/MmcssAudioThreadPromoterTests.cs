using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Scheduling;
using Sholto.Data;

namespace Sholto.App.Audio.Tests.Scheduling;

public class MmcssAudioThreadPromoterTests
{
    private sealed class FakeScheduling : IThreadScheduling
    {
        public string? Name;
        public int CurrentThreadId() => 0;
        public void NameCurrentThread(string name) => Name = name;
        public bool SetCurrentThreadIdle() => true;
        public bool SetRtTimeLimit(long microseconds) => true;
    }

    /// <summary>Keeps each line with the managed thread that wrote it.</summary>
    private sealed class ThreadLog : ILog
    {
        public readonly ConcurrentQueue<(LogLevel Level, string Message, int ThreadId)> Lines = new();

        public void Write(LogLevel level, string message) =>
            Lines.Enqueue((level, message, Environment.CurrentManagedThreadId));
    }

    private static readonly MmcssJoin Joined = new(true, 7, 0);

    private static ThreadLog Announce(FakeScheduling scheduling, FakeMmcss mmcss, AudioPriorityOptions? options = null)
    {
        var log = new ThreadLog();
        new MmcssAudioThreadPromoter(scheduling, mmcss, Options.Create(options ?? new AudioPriorityOptions()), log).Announce();
        return log;
    }

    private static (LogLevel Level, string Message, int ThreadId) WaitForLine(ThreadLog log)
    {
        var deadline = DateTime.UtcNow.AddSeconds(2);
        while (log.Lines.IsEmpty && DateTime.UtcNow < deadline) Thread.Sleep(10);
        return Assert.Single(log.Lines);
    }

    [Fact]
    public void Announce_joins_Pro_Audio_on_the_calling_thread()
    {
        var mmcss = new FakeMmcss(Joined);
        Announce(new FakeScheduling(), mmcss);
        Assert.Equal("Pro Audio", mmcss.Task);
        Assert.Equal(Environment.CurrentManagedThreadId, mmcss.ThreadId);
    }

    [Fact]
    public void Announce_names_the_thread_sholto_audio()
    {
        var scheduling = new FakeScheduling();
        Announce(scheduling, new FakeMmcss(Joined));
        Assert.Equal("sholto-audio", scheduling.Name);
    }

    [Fact]
    public void Disabled_priority_does_not_join()
    {
        var mmcss = new FakeMmcss(Joined);
        var scheduling = new FakeScheduling();
        var log = Announce(scheduling, mmcss, new AudioPriorityOptions { Enabled = false });
        Thread.Sleep(200);
        Assert.Equal(0, mmcss.Calls);
        Assert.Null(scheduling.Name);
        Assert.Empty(log.Lines);
    }

    [Fact]
    public void A_join_is_logged_off_the_audio_thread()
    {
        var log = Announce(new FakeScheduling(), new FakeMmcss(Joined));
        var line = WaitForLine(log);
        Assert.Equal(LogLevel.Info, line.Level);
        Assert.Equal("audio thread joined MMCSS 'Pro Audio' (task index 7)", line.Message);
        Assert.NotEqual(Environment.CurrentManagedThreadId, line.ThreadId);
    }

    [Fact]
    public void A_failed_join_is_logged_with_its_error()
    {
        var log = Announce(new FakeScheduling(), new FakeMmcss(new MmcssJoin(false, 0, 1552)));
        var line = WaitForLine(log);
        Assert.Equal(LogLevel.Warn, line.Level);
        Assert.Equal("audio thread could not join MMCSS 'Pro Audio' (error 1552); it stays at normal priority", line.Message);
    }
}
