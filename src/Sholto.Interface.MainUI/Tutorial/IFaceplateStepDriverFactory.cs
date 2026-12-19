using Sholto.Interface.Faceplate.ViewModels;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds the tour's driver over the controller guide's view model.</summary>
public interface IFaceplateStepDriverFactory
{
    ITutorialFaceplate Create(FaceplateViewModel faceplate);
}
