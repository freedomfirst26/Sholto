namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>What moves a tour step on: <see cref="Next"/> waits for the DJ to press Next (a read step); every
/// other value waits for that move in the app (a try step).</summary>
public enum TutorialAdvance
{
    Next,
    SearchOpened,
    SearchTyped,
    SearchClosed,
    DeckLoaded,
    DeckPlaying,
    MarkerAdded,
    TunerOpened,
    TunerClosed,
    FaceplateOpened,
    FaceplateClosed,
    ControlPressed,
}
