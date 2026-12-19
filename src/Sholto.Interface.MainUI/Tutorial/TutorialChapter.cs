namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>A chapter of the tour: its menu row (title, icon, essential mark) and its steps in order.</summary>
/// <param name="IconKey">A geometry resource key in <c>Themes/TourIcons.axaml</c>.</param>
/// <param name="IsEssential">Part of the first-run path.</param>
public sealed record TutorialChapter(string Id, string Title, string IconKey, bool IsEssential, TutorialNeed Need,
    IReadOnlyList<TutorialStep> Steps);
