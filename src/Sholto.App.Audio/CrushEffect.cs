using System.Threading;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>
/// Per-deck bitcrusher, the lo-fi grit of Rekordbox's / Pioneer's CRUSH: while engaged it reduces the
/// bit depth and the sample rate of the deck together, driven by one Amount knob.
///
/// Amount 0..1 sweeps bit depth from 8 down to 3 bits (linearly in bits) and the sample-and-hold
/// factor from 4x up to 16x (exponentially, so each step of the knob is the same musical interval of
/// aliasing). Even the bottom of the knob is plainly crushed (8 bits at a quarter of the sample rate), so
/// it is clearly audible on any track the moment it is on. Both are fractional, so the knob sweeps
/// without steps. Fully wet by default; rounding keeps the level, so engaging is not a volume jump.
///
/// Click-free: Amount is smoothed per sample (~20 ms one pole) and engage/disengage ramps the crushed
/// signal in and out over ~5 ms, crossfaded against the dry input. Disengaged and settled, Process
/// returns without touching the buffer. Nothing is allocated after construction.
/// </summary>
public sealed class CrushEffect : DeckEffect
{
    /// <inheritdoc/>
    public override string EffectId => "crush";

    private readonly EffectParam[] _paramTable;

    /// <inheritdoc/>
    public override ReadOnlySpan<EffectParam> Params => _paramTable;

    /// <inheritdoc/>
    protected override void SetEffectParam(int paramId, double value)
    {
        switch (paramId)
        {
            case 0: SetEnabled(value != 0); break;
            case 1: SetAmount(value); break;
        }
    }

    // The two ends of the Amount sweep.
    private const float MaxBits = 8f;
    private const float MinBits = 3f;
    private const float MinHold = 4f;
    private const float MaxHold = 16f;
    // Smoothing of the Amount knob (declick guard, not a DJ-tunable value).
    private const float AmountSmoothSeconds = 0.02f;

    private const float SnapEpsilon = 1e-5f;
    // Same for the knob: a float one-pole stalls ~1e-4 short of its target; 1e-3 of the knob is under 0.02 bit.
    private const float AmountSnapEpsilon = 1e-3f;

    private readonly float _gainAlpha;
    private readonly float _amountAlpha;

    private int _enabled; // 0/1, Volatile-accessed
    private float _amountTarget = DefaultAmount; // Volatile-accessed

    // Audio-thread-only state.
    private float _gain;
    private float _amount = DefaultAmount;
    private float _phase = 1f;          // >= 1 forces a capture on the next frame
    private readonly float[] _held;     // the sampled-and-quantised value, per channel
    private readonly float[] _samplePhase;

    /// <summary>Knob position a fresh effect starts at: about 5.5 bits and an 8x hold.</summary>
    public const float DefaultAmount = 0.5f;

    internal CrushEffect(SfEngine engine, AudioFormat format, IEffectOutputStage outputStage)
        : base(outputStage)
    {
        _ = engine;  // base is parameterless; param kept for API parity with the other modifiers
        _paramTable =
        [
            new(0, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
            new(1, "Amount",  0.0, 1.0, DefaultAmount, EffectParamCurve.Linear),
            MixParam,
        ];
        int channels = Math.Max(1, format.Channels);
        _held = new float[channels];
        _samplePhase = new float[channels];
        _gainAlpha = 1f - MathF.Exp(-1f / (0.005f * format.SampleRate));
        _amountAlpha = 1f - MathF.Exp(-1f / (AmountSmoothSeconds * format.SampleRate));
        _samplePhase.AsSpan().Fill(1f);
    }

    /// <summary>Engage (true) or release (false). Safe to call from any thread.</summary>
    public void SetEnabled(bool on) => Volatile.Write(ref _enabled, on ? 1 : 0);

    /// <summary>Set the crush knob, 0..1 (clamped). Safe to call from any thread.</summary>
    public void SetAmount(double amount)
    {
        if (double.IsNaN(amount)) return;
        Volatile.Write(ref _amountTarget, (float)Math.Clamp(amount, 0.0, 1.0));
    }

    /// <inheritdoc/>
    protected override void ResetControlTargets() => SetEnabled(false);

    /// <inheritdoc/>
    protected override void ResetState()
    {
        _gain = 0f;
        _phase = 1f;
        Array.Clear(_held);
        _samplePhase.AsSpan().Fill(1f);
    }

    /// <summary>Bit depth for a knob position.</summary>
    private float BitsFor(float amount) => MaxBits - (MaxBits - MinBits) * amount;

    /// <summary>Sample-and-hold factor (input frames per held frame) for a knob position.</summary>
    private float HoldFor(float amount) => MinHold * MathF.Pow(MaxHold / MinHold, amount);

    protected override void ProcessBuffer(Span<float> buffer, int channels)
    {
        bool on = Volatile.Read(ref _enabled) != 0;
        float targetGain = on ? 1f : 0f;
        float gain = _gain;
        if (!on && gain < 1e-5f)
        {
            _gain = 0f;
            return;
        }

        float amountTarget = Volatile.Read(ref _amountTarget);
        float amount = _amount;
        float phase = _phase;
        int heldCount = _held.Length;
        int chCount = Math.Min(channels, heldCount);

        int frames = buffer.Length / channels;
        for (int i = 0; i < frames; i++)
        {
            gain += (targetGain - gain) * _gainAlpha;
            if (MathF.Abs(targetGain - gain) < SnapEpsilon) gain = targetGain; // a one-pole never lands; settle it
            amount += (amountTarget - amount) * _amountAlpha;
            if (MathF.Abs(amountTarget - amount) < AmountSnapEpsilon) amount = amountTarget;

            phase += 1f / HoldFor(amount);
            int baseIdx = i * channels;
            if (phase >= 1f)
            {
                phase -= 1f;
                if (phase >= 1f) phase = 0f;
                float half = MathF.Pow(2f, BitsFor(amount) - 1f);
                for (int ch = 0; ch < chCount; ch++)
                    _held[ch] = MathF.Floor(buffer[baseIdx + ch] * half + 0.5f) / half;
            }

            for (int ch = 0; ch < chCount; ch++)
            {
                float input = buffer[baseIdx + ch];
                buffer[baseIdx + ch] = input + (_held[ch] - input) * gain;
            }
        }

        _gain = gain;
        _amount = amount;
        _phase = phase;
    }

    public override float ProcessSample(float sample, int channel)
    {
        // Single-sample path: not the hot path (Process handles real playback). Each channel keeps its
        // own hold phase here, since the calls are not grouped into frames.
        if ((uint)channel >= (uint)_held.Length) return sample;

        bool on = Volatile.Read(ref _enabled) != 0;
        float targetGain = on ? 1f : 0f;
        _gain += (targetGain - _gain) * _gainAlpha;
        if (MathF.Abs(targetGain - _gain) < SnapEpsilon) _gain = targetGain;
        float amountTarget = Volatile.Read(ref _amountTarget);
        _amount += (amountTarget - _amount) * _amountAlpha;
        if (MathF.Abs(amountTarget - _amount) < AmountSnapEpsilon) _amount = amountTarget;

        float phase = _samplePhase[channel] + 1f / HoldFor(_amount);
        if (phase >= 1f)
        {
            phase -= 1f;
            if (phase >= 1f) phase = 0f;
            float half = MathF.Pow(2f, BitsFor(_amount) - 1f);
            _held[channel] = MathF.Floor(sample * half + 0.5f) / half;
        }
        _samplePhase[channel] = phase;

        return sample + (_held[channel] - sample) * _gain;
    }
}
