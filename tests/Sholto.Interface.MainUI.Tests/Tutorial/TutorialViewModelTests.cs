using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

public sealed class TutorialViewModelTests
{
    [Fact]
    public void Startup_offers_the_welcome_when_nothing_is_saved()
    {
        var rig = new TutorialRig();

        rig.Settle();
        rig.Settle();

        Assert.Equal([TourMenuMood.Welcome], rig.Menu.Opened);
    }

    [Theory]
    [InlineData(TutorialStatus.Declined)]
    [InlineData(TutorialStatus.Finished)]
    [InlineData(TutorialStatus.InProgress)]
    public void Startup_offers_nothing_when_declined_finished_or_in_progress(TutorialStatus status)
    {
        var rig = new TutorialRig(new TutorialProgress(status, "a.2", []));

        rig.Settle();

        Assert.Empty(rig.Menu.Opened);
    }

    [Fact]
    public void Startup_offers_nothing_when_the_option_is_off()
    {
        var rig = new TutorialRig(offer: false);

        rig.Settle();

        Assert.Empty(rig.Menu.Opened);
    }

    [Fact]
    public void Start_shows_the_first_essential_step_and_saves_in_progress()
    {
        var rig = new TutorialRig();

        rig.Tour.StartEssentials();

        Assert.True(rig.Tour.IsShowing);
        Assert.Equal("a.1", rig.Tour.CurrentStep?.Id);
        Assert.Equal(TutorialStatus.InProgress, rig.LastSaved.Status);
        Assert.Equal("a.1", rig.LastSaved.StepId);
        Assert.Empty(rig.LastSaved.DoneChapters);
        Assert.Equal(new Origin(InterfaceIds.MainUI, "tour", "step"), rig.Sender.Saved[^1].Origin);
    }

    [Fact]
    public void Next_through_a_chapter_marks_it_done()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();

        rig.Tour.Next();
        Assert.Equal("a.2", rig.Tour.CurrentStep?.Id);
        Assert.Equal(2, rig.Tour.StepNumber);
        Assert.Equal(2, rig.Tour.StepCount);
        rig.Tour.Next();

        Assert.Equal(["a"], rig.Tour.Progress.DoneChapters);
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
        Assert.Equal(["a"], rig.LastSaved.DoneChapters);
    }

    [Fact]
    public void Back_stops_at_the_chapters_first_step()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();
        rig.Tour.Next();

        rig.Tour.Back();
        Assert.Equal("a.1", rig.Tour.CurrentStep?.Id);
        rig.Tour.Back();

        Assert.Equal("a.1", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void Pause_hides_and_keeps_the_step()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();
        rig.Tour.Next();
        var saves = rig.Sender.Saved.Count;

        rig.Tour.Pause();

        Assert.False(rig.Tour.IsShowing);
        Assert.Equal("a.2", rig.Tour.CurrentStep?.Id);
        Assert.Equal(saves + 1, rig.Sender.Saved.Count);
        Assert.Equal(TutorialStatus.InProgress, rig.LastSaved.Status);
        Assert.Equal("a.2", rig.LastSaved.StepId);
    }

    [Fact]
    public void Resume_starts_at_the_saved_step()
    {
        var rig = new TutorialRig(new TutorialProgress(TutorialStatus.InProgress, "b.read", ["a"]));

        rig.Tour.StartEssentials();

        Assert.Equal("b.read", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void An_unknown_saved_step_resumes_at_the_first_essential_chapter_not_done()
    {
        var rig = new TutorialRig(new TutorialProgress(TutorialStatus.InProgress, "bogus.step", ["a"]));

        rig.Tour.StartEssentials();

        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void A_try_step_waits_then_moves_on_after_the_delay()
    {
        var rig = OnLoadPick();

        rig.Load(0, "/music/one.mp3");
        Assert.True(rig.Tour.IsSucceeded);
        Assert.Equal(GuideStepMode.Try, rig.Tour.Mode);

        rig.Wait(699);
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
        rig.Wait(2);

        Assert.Equal("b.read", rig.Tour.CurrentStep?.Id);
        Assert.False(rig.Tour.IsSucceeded);
    }

    [Fact]
    public void A_load_on_the_other_deck_does_not_count()
    {
        var rig = OnLoadPick();

        rig.Load(1, "/music/one.mp3");

        Assert.False(rig.Tour.IsSucceeded);
    }

    [Fact]
    public void The_track_already_loaded_does_not_count()
    {
        var rig = new TutorialRig();
        rig.Load(0, "/music/one.mp3");
        rig.Tour.StartEssentials();
        rig.Tour.Next();
        rig.Tour.Next();
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);

        rig.Load(0, "/music/one.mp3");
        Assert.False(rig.Tour.IsSucceeded);
        rig.Load(0, "/music/two.mp3");

        Assert.True(rig.Tour.IsSucceeded);
    }

    [Fact]
    public void A_controller_step_shows_its_control_and_finishes_on_its_press()
    {
        var rig = new TutorialRig(new TutorialProgress(TutorialStatus.InProgress, null, ["a", "b"]));
        var faceplate = new TutorialRig.FakeFaceplate();
        rig.Stage.Faceplate = faceplate;

        rig.Tour.StartEssentials();
        Assert.Equal("d.play", rig.Tour.CurrentStep?.Id);
        Assert.Equal([("deck.play", 0)], faceplate.Shown);

        faceplate.Press("deck.jog", 0);
        Assert.False(rig.Tour.IsSucceeded);
        faceplate.Press("deck.play", 0);

        Assert.True(rig.Tour.IsSucceeded);
    }

    [Fact]
    public void A_chapter_needing_a_loaded_deck_starts_with_load_pick_when_deck_1_is_empty()
    {
        var rig = new TutorialRig();

        rig.Tour.StartChapter("c");
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
        rig.Load(0, "/music/one.mp3");
        rig.Wait(701);

        Assert.Equal("c.1", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void A_chapter_needing_a_loaded_deck_starts_at_once_when_deck_1_is_loaded()
    {
        var rig = new TutorialRig();
        rig.Load(0, "/music/one.mp3");

        rig.Tour.StartChapter("c");

        Assert.Equal("c.1", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void TargetMissing_skips_the_step()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();

        rig.Tour.TargetMissing();

        Assert.Equal("a.2", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void TargetMissing_on_a_chapters_last_step_ends_it()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();
        rig.Tour.Next();

        rig.Tour.TargetMissing();

        Assert.Equal(["a"], rig.Tour.Progress.DoneChapters);
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void A_chapter_run_ends_by_hiding_and_opening_the_menu()
    {
        var rig = new TutorialRig();
        rig.Tour.StartChapter("a");
        rig.Tour.Next();

        rig.Tour.Next();

        Assert.False(rig.Tour.IsShowing);
        Assert.Equal(["a"], rig.Tour.Progress.DoneChapters);
        Assert.Equal([TourMenuMood.Menu], rig.Menu.Opened);
    }

    [Fact]
    public void Finishing_the_essentials_saves_finished_and_opens_the_menu_finished()
    {
        var rig = new TutorialRig(new TutorialProgress(TutorialStatus.InProgress, null, ["a", "b"]));
        var faceplate = new TutorialRig.FakeFaceplate();
        rig.Stage.Faceplate = faceplate;
        rig.Tour.StartEssentials();

        faceplate.Press("deck.play", 0);
        rig.Wait(700);

        Assert.False(rig.Tour.IsShowing);
        Assert.Equal(TutorialStatus.Finished, rig.LastSaved.Status);
        Assert.Equal(["a", "b", "d"], rig.LastSaved.DoneChapters);
        Assert.Equal([TourMenuMood.Finished], rig.Menu.Opened);
    }

    [Fact]
    public void Read_step_keys_drive_the_tour()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();

        Assert.True(rig.Tour.HandleKey(Key.Enter, KeyModifiers.None));
        Assert.Equal("a.2", rig.Tour.CurrentStep?.Id);
        Assert.True(rig.Tour.HandleKey(Key.Back, KeyModifiers.None));
        Assert.Equal("a.1", rig.Tour.CurrentStep?.Id);
        Assert.False(rig.Tour.HandleKey(Key.Space, KeyModifiers.None));
        Assert.True(rig.Tour.HandleKey(Key.Escape, KeyModifiers.None));

        Assert.False(rig.Tour.IsShowing);
        Assert.Equal("a.1", rig.Tour.CurrentStep?.Id);
    }

    [Fact]
    public void Try_step_keys_pass_through_except_F1()
    {
        var rig = OnLoadPick();

        Assert.False(rig.Tour.HandleKey(Key.Enter, KeyModifiers.None));
        Assert.False(rig.Tour.HandleKey(Key.Escape, KeyModifiers.None));
        Assert.False(rig.Tour.HandleKey(Key.D1, KeyModifiers.None));
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
        Assert.True(rig.Tour.HandleKey(Key.F1, KeyModifiers.None));

        Assert.False(rig.Tour.IsShowing);
    }

    [Fact]
    public void F1_when_hidden_opens_the_menu()
    {
        var rig = new TutorialRig(new TutorialProgress(TutorialStatus.InProgress, "a.2", []));

        Assert.False(rig.Tour.HandleKey(Key.Enter, KeyModifiers.None));
        Assert.True(rig.Tour.HandleKey(Key.F1, KeyModifiers.None));

        Assert.Equal([TourMenuMood.Menu], rig.Menu.Opened);
    }

    [Fact]
    public void Faceplate_open_makes_the_mode_bare()
    {
        var rig = new TutorialRig();
        rig.Tour.StartEssentials();
        Assert.Equal(GuideStepMode.Read, rig.Tour.Mode);

        rig.Stage.IsFaceplateOpen = true;

        Assert.Equal(GuideStepMode.Bare, rig.Tour.Mode);
    }

    [Fact]
    public void Decline_saves_declined()
    {
        var rig = new TutorialRig();

        rig.Tour.Decline();

        Assert.Equal(TutorialStatus.Declined, rig.LastSaved.Status);
        Assert.Equal(TutorialStatus.Declined, rig.Tour.Progress.Status);
    }

    [Fact]
    public void Motion_and_pulse_come_from_preference_and_options()
    {
        var rig = new TutorialRig(reducedMotion: true, pulseMs: 900);

        Assert.True(rig.Tour.IsMotionReduced);
        Assert.Equal(TimeSpan.FromMilliseconds(900), rig.Tour.PulsePeriod);
    }

    private static TutorialRig OnLoadPick()
    {
        var rig = new TutorialRig(new TutorialProgress(TutorialStatus.InProgress, "load.pick", ["a"]));
        rig.Tour.StartEssentials();
        Assert.Equal("load.pick", rig.Tour.CurrentStep?.Id);
        return rig;
    }
}
