using Sholto.App.Decks;
using Sholto.App.Glance;
using Sholto.App.Library;
using Sholto.App.Loading;
using Sholto.App.Mixer;
using Sholto.App.Performance;

namespace Sholto.App;

/// <summary>The headless application core, built together over the two deck sessions: the decks, the
/// play/brake requests, the mixer, the library, deck markers, deck hot cues, the deck cue points, the track loader and the backspin release setting, the search pick, the Track List and the whole-library analysis. No Avalonia types,
/// no dispatcher: interfaces and the composition root take what they need from it.</summary>
public sealed class CoreStack(
    IDecks decks,
    IPlaybackRequests playback,
    IMixer mixer,
    ILibrarySession library,
    IDeckMarkers markers,
    IDeckHotCues hotCues,
    IDeckCuePoint cuePoint,
    ITrackLoader loader,
    IBackspinFeel backspinFeel,
    ISearchPick searchPick,
    ITrackList trackList,
    LibraryAnalysisHandler libraryAnalysis)
{
    public IDecks Decks { get; } = decks;
    public IPlaybackRequests Playback { get; } = playback;
    public IMixer Mixer { get; } = mixer;
    public ILibrarySession Library { get; } = library;
    public IDeckMarkers Markers { get; } = markers;
    public IDeckHotCues HotCues { get; } = hotCues;
    public IDeckCuePoint CuePoint { get; } = cuePoint;
    public ITrackLoader Loader { get; } = loader;
    public IBackspinFeel BackspinFeel { get; } = backspinFeel;
    public ISearchPick SearchPick { get; } = searchPick;
    public ITrackList TrackList { get; } = trackList;
    public LibraryAnalysisHandler LibraryAnalysis { get; } = libraryAnalysis;
}
