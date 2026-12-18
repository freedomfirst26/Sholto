using System.Threading;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>
/// Per-deck TRIM: a gain ahead of the EQ (it is the first modifier on a deck's chain), driven by one Position knob.
/// Position 0..1: 0 is silent, 0.5 is unity (0 dB), 1 is <see cref="TrimOptions.MaxDb"/> of boost. Below the centre the
/// gain is linear in amplitude, so the bottom is true silence; above it the knob is linear in dB.
///
/// The gain is smoothed per sample (~10 ms one pole) so a knob turn does not zip. While the gain is settled at
/// unity, Process returns without touching the buffer (bit-identical to no trim). Nothing is allocated after
/// construction; the knob target is a Volatile float.
/// </summary>
public sealed class TrimEffect : DeckEffect
{
    /// <summary>The id this effect answers to on <see cref="IDeckEffects.SetParam"/>.</summary>
    public const string EffectKey = "trim";

    /// <summary>The Position parameter's id.</summary>
    public const int PositionParamId = 1;

    /// <summary>Knob position a fresh effect starts at: the centre, unity.</summary>
    public const double DefaultPosition = 0.5;

    // Smoothing of the gain (declick guard, not a DJ-tunable value).
    private const float SmoothSeconds = 0.01f;
    private const float SnapEpsilon = 1e-5f;

    private readonly EffectParam[] _paramTable;
    private readonly float _alpha;
    private readonly double _maxDb;

    private float _targetGain = 1f;   // Volatile-accessed
    private float _gain = 1f;         // audio thread only

    internal TrimEffect(SfEngine engine, AudioFormat format, IEffectOutputStage outputStage, TrimOptions options)
        : base(outputStage)
    {
        _ = engine;  // base is parameterless; param kept for API parity with the other modifiers
        _maxDb = options.MaxDb;
        _alpha = 1f - MathF.Exp(-1f / (SmoothSeconds * format.SampleRate));
        _paramTable =
        [
            new(PositionParamId, "Position", 0.0, 1.0, DefaultPosition, EffectParamCurve.Linear),
            MixParam,
        ];
    }

    /// <inheritdoc/>
    public override string EffectId => EffectKey;

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <inheritdoc/>
    protected override void SetEffectParam(int paramId, double value)
    {
        if (paramId == PositionParamId) SetPosition(value);
    }

    /// <summary>Set the knob, 0..1 (clamped; NaN ignored). Safe to call from any thread.</summary>
    public void SetPosition(double position)
    {
        if (double.IsNaN(position)) return;
        Volatile.Write(ref _targetGain, GainFor(Math.Clamp(position, 0.0, 1.0)));
    }

    /// <summary>The linear gain of a knob position.</summary>
    private float GainFor(double position) =>
        position >= DefaultPosition
            ? (float)Math.Pow(10.0, _maxDb * (position - DefaultPosition) * 2.0 / 20.0)
            : (float)(position * 2.0);

    /// <inheritdoc/>
    protected override void ResetState()
    {
        // The knob is a physical position, not signal state: a track change must not move it.
    }

    /// <inheritdoc/>
    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        float target = Volatile.Read(ref _targetGain);
        float gain = _gain;
        if (gain == 1f && target == 1f) return;

        int frames = buffer.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            gain += (target - gain) * _alpha;
            if (MathF.Abs(target - gain) < SnapEpsilon) gain = target;
            int b = i * channels;
            for (int ch = 0; ch < channels; ch++) buffer[b + ch] *= gain;
        }
        _gain = gain;
    }

    /// <inheritdoc/>
    public override float ProcessSample(float sample, int channel)
    {
        // Single-sample path: not the hot path (Process handles real playback).
        float target = Volatile.Read(ref _targetGain);
        _gain += (target - _gain) * _alpha;
        if (MathF.Abs(target - _gain) < SnapEpsilon) _gain = target;
        return sample * _gain;
    }
}
