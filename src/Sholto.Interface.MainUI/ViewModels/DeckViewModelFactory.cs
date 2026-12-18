using Microsoft.Extensions.Options;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Holds the collaborators every <see cref="DeckViewModel"/> shares (the bus, the theme, the
/// display options) and creates one per call for the deck it is handed.</summary>
public sealed class DeckViewModelFactory(
    IEventSubscriber subscriber,
    ICommandSender sender,
    IThemeContext theme,
    IOptions<FeatureOptions> features,
    IOptions<DeckViewOptions> deckView,
    IOptions<WaveformStyleOptions> waveformStyle,
    INoPeaksFactory peaksFactory,
    IDiscBloomFactory bloomFactory,
    IFrameClock clock) : IDeckViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly ICommandSender _sender = sender;
    private readonly IThemeContext _theme = theme;
    private readonly IOptions<FeatureOptions> _features = features;
    private readonly IOptions<DeckViewOptions> _deckView = deckView;
    private readonly WaveformStyleOptions _waveformStyle = waveformStyle.Value;
    private readonly INoPeaksFactory _peaksFactory = peaksFactory;
    private readonly IDiscBloomFactory _bloomFactory = bloomFactory;
    private readonly IFrameClock _clock = clock;

    public DeckViewModel Create(int deck) =>
        new(deck, _subscriber, _bloomFactory,
            new DeckTuneEditorCommands(deck, _sender),
            new DeckChipLevels(_deckView.Value.StemChipMinOpacity),
            new DeckRingColour(_theme),
            new DeckTempoDisplay(),
            new DeckAnalysisDisplay(_peaksFactory.None(), _theme),
            new DeckSectionMap(_features.Value.ShowSectionMap),
            new DeckGridFitDisplay(_deckView.Value.ShowGridFit, new GridFitMarkFactory(), _deckView.Value.GridFitMarkThresholdMs),
            _clock, _deckView.Value.BeatFxLabelLingerSeconds,
            _waveformStyle.DeckDevicePixelsPerDetailColumn, _waveformStyle.DeckMinifyAboveColumnsPerDevicePixel);
}
