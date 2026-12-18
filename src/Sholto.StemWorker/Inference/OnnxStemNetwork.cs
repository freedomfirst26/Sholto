using Microsoft.ML.OnnxRuntime;
using Sholto.StemWorker.Dsp;

namespace Sholto.StemWorker.Inference;

public sealed class OnnxStemNetwork(InferenceSession session, StemComputeDevice device) : IStemNetwork
{
    private readonly InferenceSession _session = session;
    private readonly RunOptions _run = new();
    private readonly string[] _inputs = ["mag", "mix"];
    private readonly string[] _outputs = ["spec_out", "wave_out"];

    public StemComputeDevice Device { get; } = device;

    public void Run(float[] spectrum, float[] mix, float[] spectrumOut, float[] waveOut)
    {
        using var magValue = OrtValue.CreateTensorValueFromMemory(spectrum, [1, HtdemucsShape.SpectrumChannels, HtdemucsShape.Bins, HtdemucsShape.Frames]);
        using var mixValue = OrtValue.CreateTensorValueFromMemory(mix, [1, HtdemucsShape.Channels, HtdemucsShape.Segment]);
        using var specOut = OrtValue.CreateTensorValueFromMemory(spectrumOut,
            [1, HtdemucsShape.Sources, HtdemucsShape.SpectrumChannels, HtdemucsShape.Bins, HtdemucsShape.Frames]);
        using var waveValue = OrtValue.CreateTensorValueFromMemory(waveOut,
            [1, HtdemucsShape.Sources, HtdemucsShape.Channels, HtdemucsShape.Segment]);
        _session.Run(_run, _inputs, [magValue, mixValue], _outputs, [specOut, waveValue]);
    }

    public void Dispose()
    {
        _run.Dispose();
        _session.Dispose();
    }
}
