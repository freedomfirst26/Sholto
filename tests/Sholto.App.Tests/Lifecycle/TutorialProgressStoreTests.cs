using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Data;

namespace Sholto.App.Tests;

public class TutorialProgressStoreTests
{
    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "tour");

    private static readonly TutorialProgress Midway =
        new(TutorialStatus.InProgress, "search.fit", ["screen", "library"]);

    /// <summary>The fake database only "opens" once told to, as the app does after first paint.</summary>
    private static AppLifecycleRig OpenedRig(bool databaseAvailable = true)
    {
        var rig = new AppLifecycleRig(databaseAvailable);
        rig.Database.OpenAsync(_ => Task.CompletedTask).GetAwaiter().GetResult();
        return rig;
    }

    private static TutorialProgressStore Store(AppLifecycleRig rig) =>
        new(rig.Database, new TutorialProgressCodec(), new RecordingLogFactory());

    private static Task<TutorialProgress> Read(ITutorialProgressStore store) => store.Handle(new GetTutorialProgress());

    [Fact]
    public async Task Saved_progress_reads_back_after_a_restart()
    {
        var rig = OpenedRig();
        var first = Store(rig);
        first.Handle(new SaveTutorialProgress(Midway, Origin));
        await Read(first);

        Assert.Equal("InProgress|search.fit|screen,library", rig.Settings.Peek(SettingsKeys.TutorialProgress));

        var afterRestart = await Read(Store(rig));
        Assert.Equal(TutorialStatus.InProgress, afterRestart.Status);
        Assert.Equal("search.fit", afterRestart.StepId);
        Assert.Equal(["screen", "library"], afterRestart.DoneChapters);
    }

    [Fact]
    public async Task Nothing_saved_reads_as_not_started()
    {
        var progress = await Read(Store(OpenedRig()));

        Assert.Equal(TutorialStatus.NotStarted, progress.Status);
        Assert.Null(progress.StepId);
        Assert.Empty(progress.DoneChapters);
    }

    [Fact]
    public async Task An_unavailable_database_saves_nothing_and_reads_not_started()
    {
        var rig = OpenedRig(databaseAvailable: false);
        var store = Store(rig);

        store.Handle(new SaveTutorialProgress(Midway, Origin));
        var progress = await Read(store);

        Assert.Equal(TutorialStatus.NotStarted, progress.Status);
        Assert.Null(progress.StepId);
        Assert.Empty(progress.DoneChapters);
        Assert.Null(rig.Settings.Peek(SettingsKeys.TutorialProgress));
    }

    [Fact]
    public async Task Memory_store_returns_what_was_saved()
    {
        var store = new MemoryTutorialProgressStore();
        Assert.Equal(TutorialStatus.NotStarted, (await Read(store)).Status);

        store.Handle(new SaveTutorialProgress(Midway, Origin));
        var progress = await Read(store);

        Assert.Equal(TutorialStatus.InProgress, progress.Status);
        Assert.Equal("search.fit", progress.StepId);
        Assert.Equal(["screen", "library"], progress.DoneChapters);
    }
}
