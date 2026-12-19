namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>The controller guide as the tour drives it.</summary>
public interface ITutorialFaceplate
{
    /// <summary>Selects (lights) a control on the picture, without counting as a press.</summary>
    void Show(string controlId, int deck);

    /// <summary>A control was pressed on the controller, or clicked on the picture: (control id, deck).</summary>
    event Action<string, int>? Pressed;
}
