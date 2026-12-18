using Sholto.App.Analysis.Analyzers.Beats;
using Microsoft.EntityFrameworkCore;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Storage;
using Sholto.App.Storage.Entities;
using Sholto.Data;

namespace Sholto.App.Storage.Tests;

public class SholtoStorageTests
{
    [Fact]
    public async Task OpenAsync_on_fresh_path_creates_schema_and_returns_usable_factory()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        await using var db = factory.CreateDbContext();
        db.Tracks.Add(new Track { Path = "/a.flac", Title = "T", Artist = "A" });
        await db.SaveChangesAsync();
        Assert.Equal(1, await db.Tracks.CountAsync());
    }

    [Fact]
    public async Task BasicAnalysisCache_roundtrip_via_factory()
    {
        using var temp = new TempSqliteDatabase();
        var trackFile = Path.Combine(Path.GetTempPath(), $"sholto-cache-{Guid.NewGuid():N}.flac");
        try
        {
            await File.WriteAllBytesAsync(trackFile, new byte[] { 1, 2, 3 });
            var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);

            await using (var db = factory.CreateDbContext())
            {
                db.Tracks.Add(new Track { Path = trackFile, Title = "T", Artist = "A" });
                await db.SaveChangesAsync();
            }

            var cache = new BasicAnalysisStore(factory, new BasicAnalysisSerializer(), new RecordingLogFactory().Create("DB"));
            Assert.Null(await cache.TryGetAsync(trackFile));   // miss

            var analysis = new BasicAnalysis(
                new WaveformPeaksFactory().None(), 128.0, new double[] { 0.0 }, new double[] { 0.0 });
            await cache.PutAsync(trackFile, analysis);
            var hit = await cache.TryGetAsync(trackFile);
            Assert.NotNull(hit);
            Assert.Equal(128.0, hit!.Bpm);
        }
        finally { if (File.Exists(trackFile)) File.Delete(trackFile); }
    }

    private BasicAnalysis AnalysisWithDetail()
    {
        var peaks = new WaveformPeaks([0f, -.5f], [0f, .5f], [0f, .1f], [0f, .2f], [0f, .3f], 1024, 48000)
        {
            Detail = new WaveformDetail([1, 2, 3], [4, 5, 6], [7, 8, 9], 320, 48000),
        };
        return new BasicAnalysis(peaks, 126.2, [0.5, 1.0], [0.5]);
    }

    [Fact]
    public void Serializer_v8_roundtrips_the_detail()
    {
        var ser = new BasicAnalysisSerializer();
        var back = ser.Decode(ser.Encode(AnalysisWithDetail()))!;

        Assert.Equal([1, 2, 3], back.Peaks.Detail!.Low);
        Assert.Equal([4, 5, 6], back.Peaks.Detail.Mid);
        Assert.Equal([7, 8, 9], back.Peaks.Detail.High);
        Assert.Equal(320, back.Peaks.Detail.SamplesPerColumn);
        Assert.Equal(126.2, back.Bpm);
    }

    [Fact]
    public void Serializer_v8_roundtrips_raw_beats_and_grid_health()
    {
        var ser = new BasicAnalysisSerializer();
        var health = new GridHealth(0.96, 7.5, -0.4, 120.0, 12.5, GridVerdict.Wandering);
        var original = AnalysisWithDetail() with { RawBeatTimes = [0.5, 1.0, 1.52], RawDownbeatTimes = [0.5], GridHealth = health };

        var back = ser.Decode(ser.Encode(original))!;

        Assert.Equal([0.5, 1.0, 1.52], back.RawBeatTimes!);
        Assert.Equal([0.5], back.RawDownbeatTimes!);
        Assert.Equal(health, back.GridHealth);
    }

    [Fact]
    public void Serializer_decodes_a_v7_blob_with_no_raw_beats_and_no_health()
    {
        var ser = new BasicAnalysisSerializer();
        var original = AnalysisWithDetail();
        // A v7 blob is the v8 layout without its trailing section: two empty arrays (i32 each) and the health flag (i32).
        byte[] v7 = ser.Encode(original)[..^12];
        BitConverter.GetBytes(7u).CopyTo(v7, 0);

        var back = ser.Decode(v7)!;

        Assert.Null(back.RawBeatTimes);
        Assert.Null(back.GridHealth);
        Assert.Equal(original.Bpm, back.Bpm);
        Assert.Equal(original.BeatTimes, back.BeatTimes);
        Assert.Equal([1, 2, 3], back.Peaks.Detail!.Low);
    }

    [Fact]
    public void Serializer_no_longer_reads_a_v5_blob_because_its_tempo_came_from_the_old_fit()
    {
        var ser = new BasicAnalysisSerializer();
        var original = AnalysisWithDetail();
        // A v5 blob is the v6 layout without its trailing detail section (i32 samplesPerColumn + i32 count).
        byte[] v6 = ser.Encode(original with { Peaks = original.Peaks with { Detail = null } });
        byte[] v5 = v6[..^8];
        BitConverter.GetBytes(5u).CopyTo(v5, 0);

        Assert.Null(ser.Decode(v5));
    }

    [Fact]
    public void Serializer_Decode_PreviousVersionBlob_ReturnsNullNotThrow()
    {
        var ser = new BasicAnalysisSerializer();
        var analysis = new BasicAnalysis(
            new WaveformPeaksFactory().None(), 128.0, new double[] { 0.0 }, new double[] { 0.0 });
        byte[] blob = ser.Encode(analysis);
        Assert.NotNull(ser.Decode(blob));

        // Rewrite the version header to v3, as a pre-fix cached blob would carry.
        BitConverter.GetBytes(BasicAnalysisSerializer.Version - 2).CopyTo(blob, 0);
        Assert.Null(ser.Decode(blob));
    }
}
