namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds the tour menu over the tour it starts.</summary>
public sealed class TourMenuViewModelFactory : ITourMenuViewModelFactory
{
    public ITourMenuViewModel Create(ITutorialRunner runner) => new TourMenuViewModel(runner);
}
