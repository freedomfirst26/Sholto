namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds the tour menu over the tour it starts.</summary>
public interface ITourMenuViewModelFactory
{
    ITourMenuViewModel Create(ITutorialRunner runner);
}
