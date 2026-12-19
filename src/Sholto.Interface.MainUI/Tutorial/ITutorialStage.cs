namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>What the tour can see of the app's presentation state, to tell when a try step's move was made.</summary>
public interface ITutorialStage
{
    bool IsSearchOpen { get; }

    bool HasSearchQuery { get; }

    bool IsTunerOpen(int deck);

    bool IsFaceplateOpen { get; }

    /// <summary>Null until the controller guide's view model is attached.</summary>
    ITutorialFaceplate? Faceplate { get; }

    /// <summary>Any of the above changed.</summary>
    event Action? Changed;
}
