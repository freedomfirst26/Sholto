using System.ComponentModel;
using Sholto.Interface.Faceplate.ViewModels;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>The tour's hands on the controller guide: lights a control for a step, and reports every press.
/// A press shows up three ways on the guide's view model: a click on the picture (<c>SelectionChanged</c>), a live
/// press of a new control (<c>BlinkRequested</c>), and a live press of the control already selected, which moves
/// only <c>ActiveRowId</c>. The driver treats any of the three as a press, and its own <see cref="Show"/> as none.</summary>
public sealed class FaceplateStepDriver : ITutorialFaceplate
{
    private readonly FaceplateViewModel _faceplate;
    private bool _showing;

    public FaceplateStepDriver(FaceplateViewModel faceplate)
    {
        _faceplate = faceplate;
        _faceplate.SelectionChanged += OnSelectionChanged;
        _faceplate.BlinkRequested += OnBlinkRequested;
        _faceplate.PropertyChanged += OnPropertyChanged;
    }

    public event Action<string, int>? Pressed;

    public void Show(string controlId, int deck)
    {
        _showing = true;
        try
        {
            _faceplate.Select(controlId, deck);
        }
        finally
        {
            _showing = false;
        }
    }

    private void OnSelectionChanged(string? controlId, int deck)
    {
        if (_showing || controlId is null) return;
        Pressed?.Invoke(controlId, deck);
    }

    private void OnBlinkRequested(string controlId) => Pressed?.Invoke(controlId, _faceplate.SelectedDeck);

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FaceplateViewModel.ActiveRowId)) return;
        if (_faceplate.ActiveRowId is not { } gesture || _faceplate.Selected is not { } selected) return;
        // The guide moves ActiveRowId before it selects a newly pressed control, so a press of another control
        // arrives here while the old one is still selected; that press is reported by BlinkRequested instead.
        if (!selected.Gestures.Any(g => g.Id == gesture)) return;
        Pressed?.Invoke(selected.Id, _faceplate.SelectedDeck);
    }
}
