using Sholto.Interface.Faceplate.ViewModels;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds a <see cref="FaceplateStepDriver"/> over the controller guide's view model.</summary>
public sealed class FaceplateStepDriverFactory : IFaceplateStepDriverFactory
{
    public ITutorialFaceplate Create(FaceplateViewModel faceplate) => new FaceplateStepDriver(faceplate);
}
