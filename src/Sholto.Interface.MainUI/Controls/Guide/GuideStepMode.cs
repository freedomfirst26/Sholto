namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>How the guide draws a step and takes clicks.</summary>
public enum GuideStepMode
{
    /// <summary>A read step: full dim; clicks outside the hole are swallowed, clicks in it pass.</summary>
    Read,

    /// <summary>A try step: lighter dim; every click passes, so the DJ can work the app.</summary>
    Try,

    /// <summary>No dim, no ring: controller steps, where the Faceplate does its own pointing.</summary>
    Bare,
}
