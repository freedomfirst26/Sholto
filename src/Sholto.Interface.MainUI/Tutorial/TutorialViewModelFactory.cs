using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds the tour view model: loads the bundled script once per call and hands it the bus, the app
/// thread, the frame clock and the options.</summary>
public sealed class TutorialViewModelFactory(ITutorialScriptLoader loader, ICommandSender sender, IQueryAsker asker,
    IEventSubscriber subscriber, IAppThread appThread, IFrameClock clock, IMotionPreference motion,
    IOptions<TutorialOptions> tutorial, IOptions<GuideOptions> guide, ITourMenuViewModelFactory menus)
    : ITutorialViewModelFactory
{
    private readonly ITutorialScriptLoader _loader = loader;
    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppThread _appThread = appThread;
    private readonly IFrameClock _clock = clock;
    private readonly IMotionPreference _motion = motion;
    private readonly IOptions<TutorialOptions> _tutorial = tutorial;
    private readonly IOptions<GuideOptions> _guide = guide;
    private readonly ITourMenuViewModelFactory _menus = menus;

    public ITutorialViewModel Create(ITutorialStage stage) =>
        new TutorialViewModel(_loader.Load(), stage, _sender, _asker, _subscriber, _appThread, _clock, _motion,
            _tutorial, _guide, _menus);
}
