using Microsoft.Extensions.Options;
using Sholto.App;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio;
using Sholto.App.BeatTracking;
using Sholto.App.Decks;
using Sholto.App.Dsp;
using Sholto.App.Lifecycle;
using Sholto.App.Performance;
using Sholto.App.Storage.Labelled;
using Sholto.Data;
using Sholto.Interface.Bench.Behaviour;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Phrases;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Bench.Scenario;
using Sholto.Interface.Bench.Sound;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Mappings;

namespace Sholto.Interface.Bench;

/// <summary>
/// Entry point and composition root of the headless interface. <c>Main</c> is the one static (forced
/// by the runtime); it builds each collaborator exactly once, hands them to <see cref="BenchCli"/> and
/// runs it. All command logic lives in <see cref="BenchCli"/>. No UI toolkit and no MainUI: the graph is
/// the headless core over an immediate app thread and a manual frame clock.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        // Real MP3/WAV decode (resampled to 48 kHz): Deck.LoadStreaming falls back to it for files whose
        // rate differs from the engine's, which the streaming provider cannot resample. No ffmpeg/FLAC.
        var naudioDecoding = new NAudioDecoding();
        var decoder = new AudioFileDecoder([new Mp3DecodeStrategy(naudioDecoding), new WavDecodeStrategy(naudioDecoding)]);
        var stemStep = new NoOpStemAnalysisStep();
        var analysisProvider = new AnalysisProvider(
            compute: (_, _) => throw new NotSupportedException(
                "Sholto.Interface.Bench renders via Deck.LoadStreaming, which never reaches AnalysisProvider."));
        var appThread = new ImmediateAppThread();
        // The one console log factory: every logging collaborator below gets it.
        var logs = new ConsoleLogFactory(Console.Out);
        var deckFactory = new BenchDeckFactory(decoder, stemStep, analysisProvider, Options.Create(new WaveformBandOptions()), appThread, logs);
        var benchDeck = new BenchDeck(deckFactory);
        var crossfade = new EqualPowerCrossfade();
        var deckAdvance = new DeckAdvance(deckFactory);

        var headlessHost = new HeadlessHostFactory(benchDeck, deckFactory, decoder, deckAdvance, appThread, crossfade, logs).Create();

        // The beats command decodes like the app does (ffmpeg first) and runs the built-in beat tracker on idle-free threads.
        var beatOptions = Options.Create(new BeatTrackerOptions());
        var beatTracking = new BeatAnalyzerFactory(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }).Create(
            beatOptions, new DetectedBeatsFactory(new BeatTempoFitter(Options.Create(new BeatFitOptions()))), new BatchRunContext(), new PoolBackgroundWork());
        var beatDecoder = new AudioFileDecoder([new FallbackDecodeStrategy(new FfmpegDecodeStrategy("ffmpeg"), new Mp3DecodeStrategy(naudioDecoding)), new WavDecodeStrategy(naudioDecoding), new FfmpegDecodeStrategy("ffmpeg")]);

        // The phrases command runs the real phrase-section analyser with a recorder watching it, over a library opened read-only.
        var phraseOptions = new PhraseSectionOptions();
        var phraseTrace = new PhraseTraceRecorder();
        var phraseAnalyzer = new PhraseSectionAnalyzer(
            new BarFeatureExtractor(phraseOptions), new PhraseSectionLabeler(phraseOptions), phraseOptions, phraseTrace);
        var metricsOptions = Options.Create(new PhraseMetricsOptions());
        var matcher = new PhraseBoundaryMatcher();
        var phrases = new PhrasesCommand(
            new LabelledTrackReader(),
            new AdjustedAnalysisFactory(),
            new SectionLayoutFactory(phraseAnalyzer, new ConsoleLogFactory(TextWriter.Null).Create("Phrases")),
            phraseTrace,
            new PhraseTrackResultFactory(matcher, metricsOptions),
            new PhraseMetricsCalculator(matcher, metricsOptions),
            new PhraseReportFormatter(metricsOptions),
            Console.Out);

        return new BenchCli(
            new ScenarioFactory(),
            new OfflineRenderer(benchDeck, crossfade, new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()))),
            new FfmpegSoundMeter(),
            benchDeck,
            deckAdvance,
            headlessHost,
            crossfade,
            new InputLatencyBenchmark(headlessHost),
            new Beats.BeatsCommand(beatDecoder, beatTracking.Analyzer),
            new Stems.StemsCommand(),
            phrases,
            new Channels.ChannelTestCommand(new Channels.SingleChannelToneFactory(), Console.Out)).Run(args);
    }
}
