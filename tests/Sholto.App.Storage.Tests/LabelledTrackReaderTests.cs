using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Storage;
using Sholto.App.Storage.Entities;
using Sholto.App.Storage.Labelled;
using Sholto.Data;

namespace Sholto.App.Storage.Tests;

public sealed class LabelledTrackReaderTests
{
    private readonly LabelledTrackReader _reader = new();

    private async Task<Guid> SeedAsync(string dbPath, string crateName)
    {
        var contexts = await new ContextCapturingStorage().OpenAsync(dbPath);
        var id = Guid.NewGuid();
        var analysis = new BasicAnalysis(new WaveformPeaks([], [], [], [], [], 512, EngineAudio.SampleRate), 128.0, [0.0, 0.5], [0.0]);
        await using var db = contexts.CreateDbContext();
        db.Tracks.Add(new Track { Id = id, Path = "/m/a.mp3", Title = "A", Artist = "X", DurationSecs = 200.5 });
        db.BasicAnalyses.Add(new BasicAnalysisRecord { TrackId = id, Data = new BasicAnalysisSerializer().Encode(analysis), FileMtime = 1, CreatedAt = DateTime.UtcNow });
        db.GridAdjustments.Add(new GridAdjustment { TrackId = id, BpmOverride = 127.5, OffsetSec = -0.04, GridVersion = 6 });
        var crate = new Crate { Name = crateName, CreatedAt = DateTime.UtcNow };
        db.Crates.Add(crate);
        db.Markers.AddRange(
            new Marker { TrackId = id, PositionSecs = 30.0, Kind = MarkerKind.Memory, CreatedAt = DateTime.UtcNow },
            new Marker { TrackId = id, PositionSecs = 10.0, Kind = MarkerKind.Memory, CreatedAt = DateTime.UtcNow },
            new Marker { TrackId = id, PositionSecs = 5.0, Kind = MarkerKind.Hot, Slot = 0, CreatedAt = DateTime.UtcNow },
            new Marker { TrackId = id, PositionSecs = 1.0, Kind = MarkerKind.Cue, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        db.CrateTracks.Add(new CrateTrack { CrateId = crate.Id, TrackId = id, Position = 0 });
        await db.SaveChangesAsync();
        return id;
    }

    [Fact]
    public async Task ReadsTheCrateWithItsAnalysisAdjustmentAndOnlyMemoryMarkers()
    {
        using var temp = new TempSqliteDatabase();
        await SeedAsync(temp.Path, "phrase-truth");

        var track = Assert.Single(_reader.ReadCrate(temp.Path, "PHRASE-TRUTH"));

        Assert.Equal("/m/a.mp3", track.Path);
        Assert.Equal("A", track.Title);
        Assert.Equal(200.5, track.DurationSec);
        Assert.Equal(128.0, track.Analysis!.Bpm);
        Assert.Equal(127.5, track.BpmOverride);
        Assert.Equal(-0.04, track.OffsetSec);
        Assert.Equal(6, track.AdjustmentGridVersion);
        Assert.Equal(new[] { 10.0, 30.0 }, track.MarkerSecs.ToArray());
    }

    [Fact]
    public async Task AnUnknownCrateThrowsAndNamesTheCratesThereAre()
    {
        using var temp = new TempSqliteDatabase();
        await SeedAsync(temp.Path, "phrase-truth");

        var ex = Assert.Throws<InvalidOperationException>(() => _reader.ReadCrate(temp.Path, "nope"));

        Assert.Contains("phrase-truth", ex.Message);
    }

    [Fact]
    public void AMissingLibraryThrowsAndIsNotCreated()
    {
        using var temp = new TempSqliteDatabase();

        Assert.Throws<FileNotFoundException>(() => _reader.ReadCrate(temp.Path, "phrase-truth"));
        Assert.False(File.Exists(temp.Path));
    }
}
