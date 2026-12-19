using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>The tour menu, shown in a ModalShell: welcome, chapter list, resume.</summary>
public interface ITourMenuViewModel : IModalContent
{
    TourMenuMood Mood { get; }

    IReadOnlyList<TourChapterRow> Chapters { get; }

    /// <summary>The row the arrows have reached; -1 = no row.</summary>
    int HighlightedIndex { get; }

    void Open(TourMenuMood mood);

    /// <summary>Plays the chapter in that row and closes.</summary>
    void Play(int index);
}
