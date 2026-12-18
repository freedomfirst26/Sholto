using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Data;

namespace Sholto.App.Storage;

/// <summary>
/// Compact binary serialization for BasicAnalysis. Each float array is written
/// as a little-endian 4-byte payload (no JSON overhead) — about 4× smaller and
/// 10× faster than JSON on a 6-minute track.
/// Layout (little-endian, version 5; versions 6 and 8 add the trailing sections below):
///   u32 version
///   f64 bpm
///   i32 samplesPerPeak
///   i32 peakCount       then min[peakCount] max[] low[] mid[] high[] as f32
///   i32 beatsCount      then beats[] as f64
///   i32 downbeatsCount  then downbeats[] as f64
/// Version 6 appends the fine waveform:
///   i32 samplesPerColumn, i32 count (0 = none), then low[count] mid[count] high[count] as u8
/// Version 8 appends the raw tracker beats and the grid health:
///   i32 rawBeatsCount then f64[], i32 rawDownbeatsCount then f64[],
///   i32 healthPresent (0/1), then if 1: f64 inlierFraction, residualRmsMs, slopeMsPerMin, worstSegmentStartSec,
///   worstSegmentMedianMs, then i32 verdict
/// </summary>
internal sealed class BasicAnalysisSerializer : IBasicAnalysisSerializer
{
    // v2: BPM from the mean (not median) of madmom's inter-beat gaps — the median
    //     biased quantized beat times high (174 DnB read 176.5).
    // v3: beatgrid phase anchored to the OPENING downbeats, not a whole-track
    //     average that madmom's wandering beats dragged ~a beat off at the start.
    // v4: waveform low/mid/high bands were identical for every track (filter state
    //     never advanced); re-analyse to bake real bands.
    // v5: BPM (0.01) and grid offset from a least-squares line through all beats, not the
    //     gap mean that extra detections biased high. Bump BeatgridAnalyzer.GridVersion with it
    //     whenever the grid itself changes, so hand offsets made against an older grid are ignored.
    // v6: appends the fine (150 columns/s) waveform. A v5 blob still decodes, with no detail: its beats and
    //     BPM are good, and the detail is filled in on load (DetailBackfillAnalysisDecorator), so tracks are
    //     NOT re-analysed. Only bump again for a change that makes an older blob wrong.
    // v7: BPM and grid from the global tempo fit (BeatTempoFitter): every beat numbered from the line, not chained
    //     from its neighbour, so fills and breaks no longer tilt the tempo and the grid no longer drifts off the
    //     kicks. The layout is the same as v6, but v5/v6 blobs hold the wrong BPM, so they are NOT readable and
    //     re-analyse on their next load.
    // Bumping invalidates cached basic analyses so tracks re-derive the fixed BPM
    // + grid (and re-bake the calibrated waveform) on next load.
    // v8: appends the raw beats/downbeats and the grid health. A v7 blob still decodes, with none of them (its BPM and
    //     grid are good, so tracks are NOT re-analysed; they just show no health). Only bump again for a change
    //     that makes an older blob wrong.
    public const uint Version = 8;

    // The oldest layout still readable (see the version history above).
    private const uint OldestReadableVersion = 7;

    public byte[] Encode(BasicAnalysis a)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(Version);
        w.Write(a.Bpm);
        w.Write(a.Peaks.SamplesPerPeak);
        WriteFloats(w, a.Peaks.Min);
        WriteFloats(w, a.Peaks.Max);
        WriteFloats(w, a.Peaks.Low);
        WriteFloats(w, a.Peaks.Mid);
        WriteFloats(w, a.Peaks.High);
        WriteDoubles(w, a.BeatTimes);
        WriteDoubles(w, a.DownbeatTimes ?? []);
        var detail = a.Peaks.Detail;
        w.Write(detail?.SamplesPerColumn ?? 0);
        w.Write(detail?.Columns ?? 0);
        if (detail is not null)
        {
            w.Write(detail.Low);
            w.Write(detail.Mid);
            w.Write(detail.High);
        }
        WriteDoubles(w, a.RawBeatTimes ?? []);
        WriteDoubles(w, a.RawDownbeatTimes ?? []);
        var h = a.GridHealth;
        w.Write(h is null ? 0 : 1);
        if (h is not null)
        {
            w.Write(h.InlierFraction);
            w.Write(h.ResidualRmsMs);
            w.Write(h.SlopeMsPerMin);
            w.Write(h.WorstSegmentStartSec);
            w.Write(h.WorstSegmentMedianMs);
            w.Write((int)h.Verdict);
        }
        return ms.ToArray();
    }

    public BasicAnalysis? Decode(byte[] blob)
    {
        if (blob.Length < 8) return null;
        using var ms = new MemoryStream(blob);
        using var r = new BinaryReader(ms);
        uint version = r.ReadUInt32();
        if (version < OldestReadableVersion || version > Version) return null;

        double bpm = r.ReadDouble();
        int spp = r.ReadInt32();
        var min  = ReadFloats(r);
        var max  = ReadFloats(r);
        var low  = ReadFloats(r);
        var mid  = ReadFloats(r);
        var high = ReadFloats(r);
        var beats = ReadDoubles(r);
        var downs = ReadDoubles(r);
        WaveformDetail? detail = null;
        if (version >= 6)
        {
            int perColumn = r.ReadInt32();
            int count = r.ReadInt32();
            if (count > 0)
                detail = new WaveformDetail(r.ReadBytes(count), r.ReadBytes(count), r.ReadBytes(count), perColumn, EngineAudio.SampleRate);
        }
        double[]? rawBeats = null, rawDowns = null;
        GridHealth? health = null;
        if (version >= 8)
        {
            rawBeats = ReadDoubles(r);
            rawDowns = ReadDoubles(r);
            if (r.ReadInt32() == 1)
                health = new GridHealth(r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), r.ReadDouble(), (GridVerdict)r.ReadInt32());
        }
        var peaks = new WaveformPeaks(min, max, low, mid, high, spp, EngineAudio.SampleRate) { Detail = detail };
        return new BasicAnalysis(peaks, bpm, beats, downs, rawBeats, rawDowns, health);
    }

    private void WriteFloats(BinaryWriter w, float[] arr)
    {
        w.Write(arr.Length);
        for (int i = 0; i < arr.Length; i++) w.Write(arr[i]);
    }
    private float[] ReadFloats(BinaryReader r)
    {
        int n = r.ReadInt32();
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = r.ReadSingle();
        return a;
    }
    private void WriteDoubles(BinaryWriter w, double[] arr)
    {
        w.Write(arr.Length);
        for (int i = 0; i < arr.Length; i++) w.Write(arr[i]);
    }
    private double[] ReadDoubles(BinaryReader r)
    {
        int n = r.ReadInt32();
        var a = new double[n];
        for (int i = 0; i < n; i++) a[i] = r.ReadDouble();
        return a;
    }
}
