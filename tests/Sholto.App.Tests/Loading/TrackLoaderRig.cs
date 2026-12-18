using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport;
using Sholto.App.Audio;
using Sholto.App.Library;
using Sholto.Data;
using Sholto.App.Decks;
using Sholto.App.Loading;

namespace Sholto.App.Tests;

/// <summary>The production <see cref="TrackLoader"/> over a scanned <see cref="LibrarySessionRig"/> (the three
/// tracks, none selected yet), a fake decoder and key analyzer, and a deck 1 whose re-analysis provider is
/// <paramref name="analysisProvider"/>; <paramref name="stems"/> builds the stem separator over the rig's reporter (default: stem worker unavailable); <paramref name="load"/> overrides the guard and undo windows. The app thread is one dedicated thread, as in the app.</summary>
internal sealed class TrackLoaderRig
{
    public static readonly Origin Origin = new(InterfaceIds.Bench, "test", "load");

    public TrackLoaderRig(
        IAudioFileDecoder decoder, IAnalysisProvider? analysisProvider = null, Key? foundKey = null,
        Func<IAnalysisReporter, IStemSeparator>? stems = null, LoadOptions? load = null)
    {
        var appThread = new SingleThreadAppThread();
        Library = new LibrarySessionRig(appThread, analysisProvider);
        Decoder = decoder as FakeAudioFileDecoder ?? new FakeAudioFileDecoder();
        KeyStore = new RecordingKeyAnalysisStore();
        Clock = new SettableFrameClock();
        var loadOptions = Options.Create(load ?? new LoadOptions());
        Guard = new LoadGuard(Clock, Library.Bus, loadOptions);
        Undo = new LoadUndo(Clock, Library.Bus, loadOptions);
        Pick = new SearchPick(Library.Library);
        Loader = new TrackLoader(
            Library.Library, new DeckPair(Library.Deck1, Library.Deck2), decoder, KeyStore,
            new FakeKeyAnalyzer(foundKey), Library.Reporter, appThread, Library.Bus, Pick,
            Guard, Undo, stems?.Invoke(Library.Reporter) ?? new UnavailableStemSeparator(),
            Logs.Create("TrackLoader"), Logs.Create("Track"));
        // On the pool, so the scan does not capture the test framework's synchronization context and wait on this blocked thread.
        Task.Run(() => Library.Library.ScanAsync("/music", null)).GetAwaiter().GetResult();
    }

    public LibrarySessionRig Library { get; }
    /// <summary>Every line the loader wrote.</summary>
    public RecordingLogFactory Logs { get; } = new();
    public FakeAudioFileDecoder Decoder { get; }
    public RecordingKeyAnalysisStore KeyStore { get; }
    public TrackLoader Loader { get; }
    public SearchPick Pick { get; }
    public SettableFrameClock Clock { get; }
    public LoadGuard Guard { get; }
    public LoadUndo Undo { get; }

    /// <summary>Highlight the row for <paramref name="track"/>.</summary>
    public void Highlight(Track track)
    {
        var index = Library.Library.Rows.ToList().FindIndex(r => r.FilePath == track.FilePath);
        Library.Library.Select(index);
    }
}
