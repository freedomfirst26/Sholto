using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The tour menu: its copy and buttons per mood, the chapter rows' states, and what each button and key asks
/// of the tour.</summary>
public class TourMenuViewModelTests
{
    private readonly RecordingRunner _runner = new();
    private readonly TourMenuViewModel _menu;

    public TourMenuViewModelTests() => _menu = new TourMenuViewModel(_runner);

    [Fact]
    public void Welcome_reads_take_the_tour_with_start_and_not_now()
    {
        _menu.Open(TourMenuMood.Welcome);

        Assert.True(_menu.IsOpen);
        Assert.Equal("WELCOME", _menu.Eyebrow);
        Assert.Equal("Take the tour?", _menu.Title);
        Assert.Equal("About 5 minutes: Sholto points, you try.", _menu.Subtitle);
        Assert.Equal(new ModalButtons("Not now", null, "Start the tour"), _menu.Buttons);
        Assert.True(_menu.CanConfirm);
        Assert.Equal(ModalTone.Accent, _menu.Tone);
        Assert.Equal(ModalWidth.Regular, _menu.Width);
        Assert.Equal(ModalScrimClick.Dismisses, _menu.ScrimClick);
        Assert.False(_menu.CapturesText);
        Assert.Equal("↑ ↓ pick · Enter plays · Esc closes", _menu.KeyHint);
    }

    [Fact]
    public void Not_now_declines_and_closes()
    {
        _menu.Open(TourMenuMood.Welcome);

        _menu.Dismiss();

        Assert.Equal(1, _runner.Declines);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Close_in_the_menu_does_not_decline()
    {
        _menu.Open(TourMenuMood.Menu);

        _menu.Dismiss();

        Assert.Equal(0, _runner.Declines);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Primary_starts_the_essentials_and_closes()
    {
        _menu.Open(TourMenuMood.Welcome);

        _menu.Confirm();

        Assert.Equal(1, _runner.EssentialStarts);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Menu_primary_reads_resume_when_in_progress()
    {
        _runner.Progress = new TutorialProgress(TutorialStatus.InProgress, "b.1", ["a"]);

        _menu.Open(TourMenuMood.Menu);

        Assert.Equal("TOUR", _menu.Eyebrow);
        Assert.Equal("The tour", _menu.Title);
        Assert.Equal("Pick up where you stopped, or choose a chapter.", _menu.Subtitle);
        Assert.Equal(new ModalButtons("Close", null, "Resume"), _menu.Buttons);
    }

    [Fact]
    public void Menu_primary_reads_start_when_not_in_progress()
    {
        _menu.Open(TourMenuMood.Menu);

        Assert.Equal("Choose a chapter, or start from the top.", _menu.Subtitle);
        Assert.Equal(new ModalButtons("Close", null, "Start the tour"), _menu.Buttons);
    }

    [Fact]
    public void Rows_show_done_current_and_not_started()
    {
        _runner.Progress = new TutorialProgress(TutorialStatus.InProgress, "b.2", ["a"]);

        _menu.Open(TourMenuMood.Menu);

        Assert.Equal(["a", "b", "c"], _menu.Chapters.Select(r => r.ChapterId));
        Assert.Equal(
            [TourChapterState.Done, TourChapterState.Current, TourChapterState.NotStarted],
            _menu.Chapters.Select(r => r.State));
        Assert.Equal([1, 2, 1], _menu.Chapters.Select(r => r.StepCount));
        Assert.Equal("Chapter B", _menu.Chapters[1].Title);
        Assert.Equal("TourIconB", _menu.Chapters[1].IconKey);
    }

    [Fact]
    public void Essential_rows_are_marked()
    {
        _menu.Open(TourMenuMood.Menu);

        Assert.Equal([true, true, false], _menu.Chapters.Select(r => r.IsEssential));
    }

    [Fact]
    public void Arrows_then_Enter_play_that_chapter()
    {
        _menu.Open(TourMenuMood.Menu);
        Assert.Equal(-1, _menu.HighlightedIndex);

        Assert.True(_menu.HandleKey(Key.Down, KeyModifiers.None));
        Assert.Equal(0, _menu.HighlightedIndex);
        _menu.HandleKey(Key.Down, KeyModifiers.None);
        _menu.HandleKey(Key.Down, KeyModifiers.None);
        _menu.HandleKey(Key.Down, KeyModifiers.None);
        Assert.Equal(2, _menu.HighlightedIndex);
        Assert.True(_menu.HandleKey(Key.Up, KeyModifiers.None));
        Assert.Equal(1, _menu.HighlightedIndex);

        Assert.True(_menu.HandleKey(Key.Enter, KeyModifiers.None));

        Assert.Equal(["b"], _runner.ChapterStarts);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Up_stops_at_the_first_row()
    {
        _menu.Open(TourMenuMood.Menu);
        _menu.HandleKey(Key.Down, KeyModifiers.None);

        _menu.HandleKey(Key.Up, KeyModifiers.None);

        Assert.Equal(0, _menu.HighlightedIndex);
    }

    [Fact]
    public void Enter_with_no_row_is_left_to_the_router()
    {
        _menu.Open(TourMenuMood.Menu);

        Assert.False(_menu.HandleKey(Key.Enter, KeyModifiers.None));
        Assert.False(_menu.HandleKey(Key.Escape, KeyModifiers.None));
        Assert.Empty(_runner.ChapterStarts);
    }

    [Fact]
    public void Finished_has_no_primary()
    {
        _menu.Open(TourMenuMood.Finished);

        Assert.Equal("TOUR", _menu.Eyebrow);
        Assert.Equal("You're set", _menu.Title);
        Assert.Equal("The essentials are done. The rest are here whenever you want them.", _menu.Subtitle);
        Assert.Equal(new ModalButtons("Close", null, null), _menu.Buttons);
        Assert.False(_menu.CanConfirm);

        _menu.Confirm();
        Assert.Equal(0, _runner.EssentialStarts);
    }

    [Fact]
    public void Open_resets_the_highlight_and_notifies_what_changed()
    {
        _menu.Open(TourMenuMood.Menu);
        _menu.HandleKey(Key.Down, KeyModifiers.None);
        _menu.Dismiss();
        var changed = new List<string?>();
        _menu.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _menu.Open(TourMenuMood.Finished);

        Assert.Equal(-1, _menu.HighlightedIndex);
        Assert.Contains(nameof(TourMenuViewModel.IsOpen), changed);
        Assert.Contains(nameof(TourMenuViewModel.Mood), changed);
        Assert.Contains(nameof(TourMenuViewModel.HighlightedIndex), changed);
        Assert.Contains(nameof(TourMenuViewModel.Title), changed);
        Assert.Contains(nameof(TourMenuViewModel.Buttons), changed);
        Assert.Contains(nameof(TourMenuViewModel.CanConfirm), changed);
        Assert.Contains(nameof(TourMenuViewModel.Chapters), changed);
        Assert.DoesNotContain(nameof(TourMenuViewModel.Eyebrow), changed);
    }

    [Fact]
    public void Factory_builds_a_menu_over_the_runner()
    {
        var menu = new TourMenuViewModelFactory().Create(_runner);
        menu.Open(TourMenuMood.Menu);

        menu.Play(0);

        Assert.Equal(["a"], _runner.ChapterStarts);
    }

    private sealed class RecordingRunner : ITutorialRunner
    {
        public TutorialScript Script { get; } = new(
        [
            Chapter("a", true, "a.1"),
            Chapter("b", true, "b.1", "b.2"),
            Chapter("c", false, "c.1"),
        ]);

        public TutorialProgress Progress { get; set; } = new(TutorialStatus.NotStarted, null, []);

        public int EssentialStarts { get; private set; }

        public int Declines { get; private set; }

        public List<string> ChapterStarts { get; } = [];

        public void StartEssentials() => EssentialStarts++;

        public void StartChapter(string chapterId) => ChapterStarts.Add(chapterId);

        public void Decline() => Declines++;

        private static TutorialChapter Chapter(string id, bool essential, params string[] stepIds) =>
            new(id, "Chapter " + id.ToUpperInvariant(), "TourIcon" + id.ToUpperInvariant(), essential, TutorialNeed.None,
                stepIds.Select(s => new TutorialStep(s, id, null, -1, CalloutSide.Auto, s, "", [], TutorialAdvance.Next, -1, null))
                    .ToList());
    }
}
