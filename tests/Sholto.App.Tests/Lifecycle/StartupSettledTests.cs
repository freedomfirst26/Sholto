using Sholto.App.Audio;
using Sholto.App.Settings;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>The App says <see cref="StartupSettled"/> once, after the folders and output-device questions are over,
/// whether starting audio worked or not.</summary>
public class StartupSettledTests
{
    private static readonly Origin Answer = AppLifecycleRig.Origin;

    private static readonly AudioDevice Speakers = new("Speakers", IsDefault: true);
    private static readonly AudioDevice Headphones = new("Headphones", IsDefault: false);

    private static string NewMusicDir() => Directory.CreateTempSubdirectory("sholto-music-").FullName;

    /// <summary>The sequence runs on the thread pool, so a test waits for its effect.</summary>
    private static async Task Eventually(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The condition never became true.");
            await Task.Delay(10);
        }
    }

    private static RecordingHandler<StartupSettled> Settled(AppLifecycleRig rig)
    {
        var settled = new RecordingHandler<StartupSettled>();
        rig.Library.Bus.Subscribe(settled);
        return settled;
    }

    [Fact]
    public async Task Startup_settles_only_after_the_output_question_is_answered()
    {
        var rig = new AppLifecycleRig(devices: [Speakers, Headphones], musicDirOverride: NewMusicDir());
        var settled = Settled(rig);

        rig.Lifecycle.Start();

        await Eventually(() => rig.DeviceAsked.Received.Count == 1);
        await Task.Delay(100);
        Assert.Empty(settled.Received);

        rig.Lifecycle.Handle(new ChooseOutputDevice("Speakers", Answer));

        await Eventually(() => settled.Received.Count == 1);
        await Task.Delay(100);
        Assert.Single(settled.Received);
        Assert.Equal("Speakers", rig.Audio.StartedOn);
    }

    [Fact]
    public async Task Startup_settles_with_no_questions_when_folders_and_device_are_saved()
    {
        var rig = new AppLifecycleRig(devices: [Speakers, Headphones]);
        await rig.Settings.SetAsync(SettingsKeys.MusicDir, NewMusicDir());
        await rig.Settings.SetAsync(SettingsKeys.AnalysisDir, Directory.CreateTempSubdirectory("sholto-analysis-").FullName);
        await rig.Settings.SetAsync(SettingsKeys.OutputDevice, "Headphones");
        var settled = Settled(rig);

        rig.Lifecycle.Start();

        await Eventually(() => settled.Received.Count == 1);
        await Task.Delay(100);
        Assert.Single(settled.Received);
        Assert.Empty(rig.FoldersAsked.Received);
        Assert.Empty(rig.DeviceAsked.Received);
    }

    [Fact]
    public async Task Startup_settles_even_when_starting_audio_fails()
    {
        var rig = new AppLifecycleRig(devices: [Speakers], musicDirOverride: NewMusicDir());
        await rig.Settings.SetAsync(SettingsKeys.OutputDevice, "Speakers");
        rig.Audio.StartFails = new InvalidOperationException("no sound card");
        var settled = Settled(rig);

        rig.Lifecycle.Start();

        await Eventually(() => settled.Received.Count == 1);
        await Task.Delay(100);
        Assert.True(rig.Audio.Started);
        Assert.Single(settled.Received);
        Assert.Contains(rig.Logs.Lines, l => l.Level == LogLevel.Error && l.Message.Contains("no sound card"));
    }
}
