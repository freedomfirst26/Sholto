using System.Threading;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>
/// Per-deck TRANS: a beat gate that chops the deck's sound on and off in time with the
/// track's beat grid, like the Pioneer TRANS effect. One chop cycle lasts
/// <see cref="Beats"/> beats (1/16 to 1); the sound plays for the first half of every
/// cycle and is cut for the second half. Cycles are locked to the grid, not to the moment
/// the pad went down, so the chops land on the beat however late the DJ presses.
///
/// Phase comes from the deck: <see cref="AttachClock"/> hands the effect the playhead and the
/// live tempo multiplier, <see cref="SetGrid"/> hands it the grid's first downbeat and beat
/// period (re-sent whenever the grid or tempo changes). The playhead is read once per
/// buffer, after the player has consumed it, so the start of the buffer is the playhead
/// minus the buffer's worth of source frames. With no clock or no grid the gate free-runs
/// on the default tempo.
///
/// Gate edges are slewed over ~3 ms so there are no clicks. Releasing the pad (disabling)
/// ramps the gate open and the effect becomes a pass-through. Mix is blended by the output
/// stage (dry against the gated signal).
///
/// Lock-free like <see cref="EchoEffect"/>: control threads write targets, the audio
/// thread reads them once per buffer; nothing allocates on the audio thread.
/// </summary>
public sealed class TransEffect : DeckEffect
{
    /// <inheritdoc/>
    public override string EffectId => "trans";

    /// <summary>Id of the enable parameter.</summary>
    public const int EnabledParamId = 0;

    /// <summary>Id of the chop-length parameter, in beats.</summary>
    public const int BeatsParamId = 1;

    private readonly EffectParam[] _paramTable;

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <inheritdoc/>
    protected override void SetEffectParam(int paramId, double value)
    {
        switch (paramId)
        {
            case EnabledParamId: SetEnabled(value != 0); break;
            case BeatsParamId: Beats = value; break;
        }
    }

    // Declick guard, not a DJ-tunable value (same status as EffectOutputStage's reset ramp).
    private const double EdgeRampSeconds = 0.003;

    // The gate is open for the first half of each cycle: a 50% gate, the Pioneer default.
    private const double OpenFraction = 0.5;

    private const double MinBeats = 1.0 / 16.0;
    private const double MaxBeats = 1.0;

    private sealed record GridRef(double AnchorSec, double BeatPeriodSec);

    private readonly int _sampleRate;
    private readonly float _edgeStep;
    private readonly GridRef _defaultGrid;

    private int _enabled; // 0/1, Volatile-accessed
    private double _beats = 0.25;
    private GridRef _grid;
    private Func<long>? _positionFrames;
    private Func<float>? _speed;

    // Audio-thread-only.
    private float _gain = 1f;
    private double _freeBeats;

    /// <summary>Chop cycle length in beats, clamped to 1/16..1. Default 1/4. Any thread.</summary>
    public double Beats
    {
        get => Volatile.Read(ref _beats);
        set => Volatile.Write(ref _beats, Math.Clamp(double.IsNaN(value) ? 0.25 : value, MinBeats, MaxBeats));
    }

    internal TransEffect(SfEngine engine, AudioFormat format, IEffectOutputStage outputStage)
        : base(outputStage)
    {
        _ = engine; // base is parameterless; param kept for API parity with the other modifiers
        _paramTable =
        [
            new(EnabledParamId, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
            new(BeatsParamId,   "Beats",   MinBeats, MaxBeats, 0.25, EffectParamCurve.Linear),
            MixParam,
        ];
        _sampleRate = format.SampleRate;
        _edgeStep = (float)(1.0 / Math.Max(1.0, EdgeRampSeconds * _sampleRate));
        _defaultGrid = new GridRef(0.0, 60.0 / DeckMixer.DefaultBpm);
        _grid = _defaultGrid;
    }

    /// <summary>Gate on (true) or pass-through (false). Any thread.</summary>
    public void SetEnabled(bool on) => Volatile.Write(ref _enabled, on ? 1 : 0);

    /// <summary>Give the effect the deck's playhead (source frames, read after the player has
    /// consumed the buffer) and live tempo multiplier. Call once, before audio runs.</summary>
    public void AttachClock(Func<long> positionFrames, Func<float> speed)
    {
        Volatile.Write(ref _speed, speed);
        Volatile.Write(ref _positionFrames, positionFrames);
    }

    /// <summary>Set the grid the gate locks to: the time of a beat and the seconds per beat, in
    /// source time. Null, or a non-positive period, goes back to the default tempo. Any thread.</summary>
    public void SetGrid(double? anchorSec, double beatPeriodSec)
    {
        Volatile.Write(ref _grid, anchorSec is { } a && beatPeriodSec > 0
            ? new GridRef(a, beatPeriodSec)
            : _defaultGrid);
    }

    /// <inheritdoc/>
    protected override void ResetControlTargets() => SetEnabled(false);

    /// <inheritdoc/>
    protected override void ResetState()
    {
        _gain = 1f;
        _freeBeats = 0.0;
    }

    /// <inheritdoc/>
    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        bool on = Volatile.Read(ref _enabled) != 0;
        int frames = buffer.Length / channels;
        var grid = Volatile.Read(ref _grid);
        double speed = Volatile.Read(ref _speed)?.Invoke() ?? 1f;
        double beatsPerFrame = speed / (_sampleRate * grid.BeatPeriodSec);

        double startBeats;
        var position = Volatile.Read(ref _positionFrames);
        if (position is null)
        {
            startBeats = _freeBeats;
            _freeBeats += frames * beatsPerFrame;
        }
        else
        {
            double startSec = (position() - frames * speed) / _sampleRate;
            startBeats = (startSec - grid.AnchorSec) / grid.BeatPeriodSec;
        }

        if (!on && _gain >= 1f) return; // settled open: pass-through

        double length = Volatile.Read(ref _beats);
        double cycle = startBeats / length;
        double phase = cycle - Math.Floor(cycle);
        double phaseStep = beatsPerFrame / length;
        float gain = _gain;
        float step = _edgeStep;

        for (int i = 0; i < frames; i++)
        {
            float target = !on || phase < OpenFraction ? 1f : 0f;
            float delta = target - gain;
            gain += delta > step ? step : delta < -step ? -step : delta;

            int baseIdx = i * channels;
            for (int ch = 0; ch < channels; ch++) buffer[baseIdx + ch] *= gain;

            phase += phaseStep;
            if (phase >= 1.0) phase -= 1.0;
            else if (phase < 0.0) phase += 1.0;
        }

        _gain = gain;
    }

    /// <summary>Single-sample path: not used for real playback (see <see cref="EchoEffect.ProcessSample"/>);
    /// passes the sample through untouched.</summary>
    public override float ProcessSample(float sample, int channel) => sample;
}
