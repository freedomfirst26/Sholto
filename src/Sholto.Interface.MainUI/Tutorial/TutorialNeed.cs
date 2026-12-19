namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>What a chapter needs before it can run. <see cref="DeckLoaded"/>: Deck 1 must hold a song, so the
/// chapter starts with the load step when Deck 1 is empty.</summary>
public enum TutorialNeed
{
    None,
    DeckLoaded,
}
