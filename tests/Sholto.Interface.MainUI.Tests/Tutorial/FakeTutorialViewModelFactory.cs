using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>Builds one <see cref="FakeTutorialViewModel"/> and keeps it for the test.</summary>
internal sealed class FakeTutorialViewModelFactory : ITutorialViewModelFactory
{
    public FakeTutorialViewModel? Tour { get; private set; }

    public ITutorialViewModel Create(ITutorialStage stage) => Tour = new FakeTutorialViewModel(stage);
}
