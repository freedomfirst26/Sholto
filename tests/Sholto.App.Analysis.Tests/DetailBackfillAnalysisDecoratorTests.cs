using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Scheduling;
using Sholto.Data;

namespace Sholto.App.Analysis.Tests;

public class DetailBackfillAnalysisDecoratorTests
{
    private readonly RecordingLogFactory _logs = new();

    private BasicAnalysis Analysis(WaveformDetail? detail) =>
        new(new WaveformPeaks([0f], [0.5f], [0f], [0f], [0f], 1024, 48000) { Detail = detail }, 120, [0.5], [0.5]);

    private sealed class FixedProvider(BasicAnalysis analysis) : IAnalysisProvider
    {
        private readonly BasicAnalysis _analysis = analysis;
        public Task<BasicAnalysis> GetAsync(DecodedTrack track, CancellationToken ct = default) => Task.FromResult(_analysis);
        public IBasicAnalysisRequest Begin(string filePath, CancellationToken ct = default) =>
            new BasicAnalysisRequest(_ => Task.FromResult(_analysis));
        public Task<BasicAnalysis> RecomputeAsync(DecodedTrack track, CancellationToken ct = default) => Task.FromResult(_analysis);
    }

    private sealed class InlineBackground : IBackgroundWork
    {
        public Task RunAsync(Action work, CancellationToken ct = default) { work(); return Task.CompletedTask; }
        public Task<T> RunAsync<T>(Func<T> work, CancellationToken ct = default) => Task.FromResult(work());
    }

    private sealed class RecordingStore : Stores.IBasicAnalysisStore
    {
        public List<BasicAnalysis> Puts { get; } = [];
        public string Name => "test";
        public Task<BasicAnalysis?> TryGetAsync(string filePath) => Task.FromResult<BasicAnalysis?>(null);
        public Task PutAsync(string filePath, BasicAnalysis analysis) { Puts.Add(analysis); return Task.CompletedTask; }
        public Task<IReadOnlyDictionary<string, double>> GetDetectedBpmsAsync() =>
            Task.FromResult<IReadOnlyDictionary<string, double>>(new Dictionary<string, double>());
    }

    [Fact]
    public async Task An_analysis_without_detail_gets_it_computed_and_written_back_with_beats_unchanged()
    {
        var store = new RecordingStore();
        var provider = new DetailBackfillAnalysisDecorator(
            new FixedProvider(Analysis(null)), new FakeDetailAnalyzer(), new InlineBackground(), store, _logs);

        var result = await provider.GetAsync(new DecodedTrack("/music/a.mp3", new float[4096], 48000, 2));

        Assert.NotNull(result.Peaks.Detail);
        Assert.Equal([0.5], result.BeatTimes);
        Assert.Equal(120, result.Bpm);
        Assert.Single(store.Puts);
        Assert.NotNull(store.Puts[0].Peaks.Detail);
    }

    [Fact]
    public async Task An_analysis_that_already_has_detail_passes_through_untouched()
    {
        var store = new RecordingStore();
        var existing = Analysis(new WaveformDetail([9], [9], [9], 320, 48000));
        var provider = new DetailBackfillAnalysisDecorator(
            new FixedProvider(existing), new FakeDetailAnalyzer(), new InlineBackground(), store, _logs);

        var result = await provider.GetAsync(new DecodedTrack("/music/a.mp3", new float[4096], 48000, 2));

        Assert.Same(existing, result);
        Assert.Empty(store.Puts);
    }
}
