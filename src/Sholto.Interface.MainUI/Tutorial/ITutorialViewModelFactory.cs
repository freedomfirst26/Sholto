namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds the tour view model over what it can see of the app.</summary>
public interface ITutorialViewModelFactory
{
    ITutorialViewModel Create(ITutorialStage stage);
}
