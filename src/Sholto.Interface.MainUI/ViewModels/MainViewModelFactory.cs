using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Holds the main view model's dependencies and builds it: <see cref="Create"/> makes the
/// toast, record-button, track-actions, system-report and faceplate-guide collaborators and hands them in through the
/// constructor.</summary>
public sealed class MainViewModelFactory(
    IThemeViewModel themes, IOverlayViewModelFactory overlays, ILibraryRowsViewModel rows, ICommandSender sender,
    IEventSubscriber subscriber, IAppThread appThread, IGlanceViewModel glance, ILoadFeedbackViewModel loadFeedback,
    TrackActionsViewModel trackActions, IOutputPickerViewModel outputPicker, IDeckViewModel deck1, IDeckViewModel deck2,
    IWaveformStyleViewModel waveformStyle, ILayoutWizardViewModel layoutWizard, ISettingsViewModel settings,
    IFoldersViewModel folders,
    ISystemReportViewModel systemReport, ICollapseToIconSequence faceplateDock, ITrackListViewModel trackList,
    IOptions<DropoutDisplayOptions>? dropoutDisplay = null, ISearchColumnWidths? searchColumns = null,
    ITutorialViewModelFactory? tutorial = null)
    : IMainViewModelFactory
{
    private readonly IOptions<DropoutDisplayOptions> _dropoutDisplay = dropoutDisplay ?? Options.Create(new DropoutDisplayOptions());
    private readonly IThemeViewModel _themes = themes;
    private readonly IOverlayViewModelFactory _overlays = overlays;
    private readonly ILibraryRowsViewModel _rows = rows;
    private readonly ICommandSender _sender = sender;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppThread _appThread = appThread;
    private readonly IGlanceViewModel _glance = glance;
    private readonly ILoadFeedbackViewModel _loadFeedback = loadFeedback;
    private readonly TrackActionsViewModel _trackActions = trackActions;
    private readonly IOutputPickerViewModel _outputPicker = outputPicker;
    private readonly IDeckViewModel _deck1 = deck1;
    private readonly IDeckViewModel _deck2 = deck2;
    private readonly IWaveformStyleViewModel _waveformStyle = waveformStyle;
    private readonly ILayoutWizardViewModel _layoutWizard = layoutWizard;
    private readonly ISettingsViewModel _settings = settings;
    private readonly IFoldersViewModel _folders = folders;
    private readonly ISystemReportViewModel _systemReport = systemReport;
    private readonly ICollapseToIconSequence _faceplateDock = faceplateDock;
    private readonly ITrackListViewModel _trackList = trackList;
    private readonly ISearchColumnWidths? _searchColumns = searchColumns;
    private readonly ITutorialViewModelFactory? _tutorial = tutorial;

    /// <summary>Call once: the handed-in view models are wired by each call. The tour, when a factory is given, watches
    /// the same search, decks and faceplate coordinator the window shows.</summary>
    public MainViewModel Create()
    {
        var faceplate = new FaceplateGuideCoordinator(_faceplateDock);
        return new(
            _themes, _rows, _sender, _subscriber, _glance, _loadFeedback, _outputPicker, _deck1, _deck2,
            _waveformStyle, _layoutWizard, _settings, _folders, _trackList,
            new ToastViewModel(_appThread, new ToastDelay()),
            new MixRecordingViewModel(_sender, _subscriber),
            new ResourcesViewModel(_subscriber),
            new DropoutViewModel(_subscriber, _appThread, TimeProvider.System, _dropoutDisplay),
            new TrackActionsCoordinator(_overlays, _trackActions),
            new SystemReportCoordinator(_systemReport),
            faceplate,
            new PhaseMeterViewModel(_subscriber),
            new VocalClashViewModel(_subscriber))
        {
            SearchColumns = _searchColumns,
            Tutorial = _tutorial?.Create(new TutorialStage(_glance, _deck1, _deck2, faceplate, new FaceplateStepDriverFactory())),
        };
    }
}
