namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>The whole tour: its chapters in order.</summary>
public sealed record TutorialScript(IReadOnlyList<TutorialChapter> Chapters);
