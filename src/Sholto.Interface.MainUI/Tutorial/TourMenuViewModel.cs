using System.ComponentModel;
using Avalonia.Input;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>The tour menu as ModalShell content: the first-run welcome, the chapter list with resume, and the
/// "you're set" screen. It only asks the <see cref="ITutorialRunner"/> to start, play a chapter or decline.</summary>
public sealed class TourMenuViewModel(ITutorialRunner runner) : ITourMenuViewModel
{
    private readonly ITutorialRunner _runner = runner;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsOpen { get; private set; }

    public TourMenuMood Mood { get; private set; } = TourMenuMood.Welcome;

    public IReadOnlyList<TourChapterRow> Chapters { get; private set; } = [];

    public int HighlightedIndex { get; private set; } = -1;

    public ModalTone Tone => ModalTone.Accent;

    public ModalWidth Width => ModalWidth.Regular;

    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public string KeyHint => "↑ ↓ pick · Enter plays · Esc closes";

    public bool CanGoBack => false;

    public string Eyebrow => Mood == TourMenuMood.Welcome ? "WELCOME" : "TOUR";

    public string Title => Mood switch
    {
        TourMenuMood.Welcome => "Take the tour?",
        TourMenuMood.Finished => "You're set",
        _ => "The tour",
    };

    public string? Subtitle => Mood switch
    {
        TourMenuMood.Welcome => "About 5 minutes: Sholto points, you try.",
        TourMenuMood.Finished => "The essentials are done. The rest are here whenever you want them.",
        _ => IsInProgress
            ? "Pick up where you stopped, or choose a chapter."
            : "Choose a chapter, or start from the top.",
    };

    public ModalButtons Buttons => Mood switch
    {
        TourMenuMood.Welcome => new ModalButtons("Not now", null, "Start the tour"),
        TourMenuMood.Finished => new ModalButtons("Close", null, null),
        _ => new ModalButtons("Close", null, IsInProgress ? "Resume" : "Start the tour"),
    };

    public bool CanConfirm => Buttons.Primary is not null;

    private bool IsInProgress => _runner.Progress.Status == TutorialStatus.InProgress;

    public void Open(TourMenuMood mood)
    {
        var before = Snapshot();
        Mood = mood;
        Chapters = BuildRows();
        HighlightedIndex = -1;
        IsOpen = true;
        var after = Snapshot();

        for (var i = 0; i < before.Length; i++)
        {
            if (!Equals(before[i].Value, after[i].Value)) Notify(after[i].Name);
        }

        // The rows are rebuilt every time, and their states may change while the mood does not.
        Notify(nameof(Chapters));
    }

    public void Play(int index)
    {
        if (index < 0 || index >= Chapters.Count) return;
        var chapterId = Chapters[index].ChapterId;
        Close();
        _runner.StartChapter(chapterId);
    }

    public void Dismiss()
    {
        if (Mood == TourMenuMood.Welcome) _runner.Decline();
        Close();
    }

    public void Back() { }

    public void Confirm()
    {
        if (!CanConfirm) return;
        Close();
        _runner.StartEssentials();
    }

    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        switch (key)
        {
            case Key.Down:
                Highlight(Math.Min(HighlightedIndex + 1, Chapters.Count - 1));
                return true;
            case Key.Up:
                Highlight(Math.Max(HighlightedIndex - 1, Chapters.Count == 0 ? -1 : 0));
                return true;
            case Key.Enter when HighlightedIndex >= 0:
                Play(HighlightedIndex);
                return true;
            default:
                return false;
        }
    }

    private void Highlight(int index)
    {
        if (HighlightedIndex == index) return;
        HighlightedIndex = index;
        Notify(nameof(HighlightedIndex));
    }

    private void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        Notify(nameof(IsOpen));
    }

    private List<TourChapterRow> BuildRows()
    {
        var progress = _runner.Progress;
        var done = progress.DoneChapters ?? [];
        var rows = new List<TourChapterRow>();
        foreach (var chapter in _runner.Script.Chapters)
        {
            var state = done.Contains(chapter.Id) ? TourChapterState.Done
                : progress.StepId is not null && chapter.Steps.Any(s => s.Id == progress.StepId) ? TourChapterState.Current
                : TourChapterState.NotStarted;
            rows.Add(new TourChapterRow(chapter.Id, chapter.Title, chapter.IconKey, chapter.IsEssential, state,
                chapter.Steps.Count));
        }

        return rows;
    }

    private (string Name, object? Value)[] Snapshot() =>
    [
        (nameof(IsOpen), IsOpen),
        (nameof(Mood), Mood),
        (nameof(HighlightedIndex), HighlightedIndex),
        (nameof(Eyebrow), Eyebrow),
        (nameof(Title), Title),
        (nameof(Subtitle), Subtitle),
        (nameof(Buttons), Buttons),
        (nameof(CanConfirm), CanConfirm),
    ];

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
