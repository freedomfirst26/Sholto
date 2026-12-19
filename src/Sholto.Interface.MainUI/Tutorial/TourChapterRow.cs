namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>One row of the tour menu.</summary>
public sealed record TourChapterRow(string ChapterId, string Title, string IconKey, bool IsEssential, TourChapterState State, int StepCount);
