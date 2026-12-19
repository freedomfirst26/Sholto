using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Storage.Labelled;
using Sholto.Data;
using Sholto.Interface.Bench.Phrases;

namespace Sholto.Interface.Bench.Tests.Phrases;

public sealed class AdjustedAnalysisFactoryTests
{
    private readonly AdjustedAnalysisFactory _factory = new();

    // 120 BPM from 0 s: a beat every 0.5 s, a downbeat every 2 s, for 20 s.
    private BasicAnalysis Basic()
    {
        var grid = new Beatgrid(0.0, 0.5, 4, 20.0);
        var (beats, downbeats) = grid.Materialise();
        return new BasicAnalysis(new WaveformPeaks([], [], [], [], [], 512, EngineAudio.SampleRate), 120.0, beats, downbeats);
    }

    private LabelledTrack Track(BasicAnalysis? basic, double? bpm = null, double offset = 0, int? version = null) =>
        new("/m/a.mp3", "a", 20.0, basic, bpm, offset, version, []);

    [Fact]
    public void WithNoSavedCorrectionTheGridIsTheDetectedOne()
    {
        var result = _factory.Create(Track(Basic()))!;

        Assert.Equal(0.0, result.DownbeatTimes[0], 6);
        Assert.Equal(2.0, result.DownbeatTimes[1], 6);
    }

    [Fact]
    public void ASavedOffsetMadeAgainstThisGridVersionShiftsTheGrid()
    {
        var result = _factory.Create(Track(Basic(), offset: 0.25, version: BeatgridAnalyzer.GridVersion))!;

        Assert.Equal(0.25, result.DownbeatTimes[0], 6);
        Assert.Equal(2.25, result.DownbeatTimes[1], 6);
    }

    [Fact]
    public void ASavedBpmOverrideRespacesTheBarsAndIsReportedAsTheBpm()
    {
        var result = _factory.Create(Track(Basic(), bpm: 60.0, version: BeatgridAnalyzer.GridVersion))!;

        Assert.Equal(60.0, result.Bpm, 6);
        Assert.Equal(4.0, result.DownbeatTimes[1] - result.DownbeatTimes[0], 6);
    }

    [Fact]
    public void ACorrectionMadeAgainstAnotherGridVersionIsIgnored()
    {
        var result = _factory.Create(Track(Basic(), bpm: 60.0, offset: 0.25, version: BeatgridAnalyzer.GridVersion - 1))!;

        Assert.Equal(0.0, result.DownbeatTimes[0], 6);
        Assert.Equal(120.0, result.Bpm, 6);
    }

    [Fact]
    public void ATrackWithNoCachedAnalysisGivesNull()
    {
        Assert.Null(_factory.Create(Track(null)));
    }
}
