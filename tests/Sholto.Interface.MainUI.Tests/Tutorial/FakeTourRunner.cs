using Sholto.Data;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>A tour runner over the bundled script with a chosen progress; it records the chapters played.</summary>
internal sealed class FakeTourRunner(TutorialScript script, TutorialProgress progress) : ITutorialRunner
{
    public TutorialScript Script { get; } = script;

    public TutorialProgress Progress { get; } = progress;

    public List<string> ChapterStarts { get; } = [];

    public void StartEssentials() { }

    public void StartChapter(string chapterId) => ChapterStarts.Add(chapterId);

    public void Decline() { }
}
