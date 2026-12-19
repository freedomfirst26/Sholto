using System.ComponentModel;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>What the tour can see: search open and typed into, each deck's tuner, and the controller guide. Raises
/// <see cref="Changed"/> when any of them moves, and builds the guide's driver once its view model is attached.</summary>
public sealed class TutorialStage : ITutorialStage
{
    private readonly IGlanceViewModel _glance;
    private readonly IDeckViewModel _deck1;
    private readonly IDeckViewModel _deck2;
    private readonly IFaceplateGuideCoordinator _faceplate;
    private readonly IFaceplateStepDriverFactory _drivers;

    public TutorialStage(IGlanceViewModel glance, IDeckViewModel deck1, IDeckViewModel deck2,
        IFaceplateGuideCoordinator faceplate, IFaceplateStepDriverFactory drivers)
    {
        _glance = glance;
        _deck1 = deck1;
        _deck2 = deck2;
        _faceplate = faceplate;
        _drivers = drivers;
        _glance.PropertyChanged += OnGlanceChanged;
        _deck1.PropertyChanged += OnDeckChanged;
        _deck2.PropertyChanged += OnDeckChanged;
        _faceplate.PropertyChanged += OnFaceplateChanged;
        BuildFaceplate();
    }

    public bool IsSearchOpen => _glance.IsOpen;

    public bool HasSearchQuery => !string.IsNullOrWhiteSpace(_glance.Query);

    public bool IsTunerOpen(int deck) => deck switch
    {
        0 => _deck1.EditOpen,
        1 => _deck2.EditOpen,
        _ => false,
    };

    public bool IsFaceplateOpen => _faceplate.IsFaceplateOpen;

    public ITutorialFaceplate? Faceplate { get; private set; }

    public event Action? Changed;

    private void OnGlanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IGlanceViewModel.IsOpen) or nameof(IGlanceViewModel.Query)) Changed?.Invoke();
    }

    private void OnDeckChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IDeckViewModel.EditOpen)) Changed?.Invoke();
    }

    private void OnFaceplateChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IFaceplateGuideCoordinator.Faceplate)) BuildFaceplate();
        if (e.PropertyName is nameof(IFaceplateGuideCoordinator.IsFaceplateOpen)
            or nameof(IFaceplateGuideCoordinator.Faceplate)) Changed?.Invoke();
    }

    private void BuildFaceplate()
    {
        if (Faceplate is not null || _faceplate.Faceplate is not { } faceplate) return;
        Faceplate = _drivers.Create(faceplate);
    }
}
