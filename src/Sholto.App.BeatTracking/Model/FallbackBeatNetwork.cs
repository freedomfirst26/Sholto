using Sholto.App.BeatTracking.Logging;

namespace Sholto.App.BeatTracking.Model;

/// <summary>The GPU network with the C# network behind it: on the first exception from the GPU it logs once, drops the GPU
/// network and uses the C# one from then on, recomputing the failing window there.</summary>
public sealed class FallbackBeatNetwork(IBeatNetwork primary, Func<IBeatNetwork> fallbackFactory, IBeatLog log) : IBeatNetwork, IDisposable
{
    private readonly Func<IBeatNetwork> _fallbackFactory = fallbackFactory;
    private readonly IBeatLog _log = log;
    private readonly object _gate = new();
    private IBeatNetwork? _primary = primary;
    private IBeatNetwork? _fallback;

    public int MaxFrames => 1500;

    /// <summary>Cuda while the GPU network is in use, Cpu after a failure.</summary>
    public BeatComputeDevice ActiveDevice
    {
        get { lock (_gate) return _primary is null ? BeatComputeDevice.Cpu : BeatComputeDevice.Cuda; }
    }

    public BeatLogits Forward(float[] spectrogram, int frames, ParallelOptions options)
    {
        IBeatNetwork? gpu;
        lock (_gate) gpu = _primary;
        if (gpu is not null)
        {
            try { return gpu.Forward(spectrogram, frames, options); }
            catch (Exception ex) when (ex is not OperationCanceledException && ex is not ArgumentOutOfRangeException) { SwitchToCpu(gpu, ex); }
        }
        return Fallback().Forward(spectrogram, frames, options);
    }

    public void TrimMemory()
    {
        IBeatNetwork? cpu;
        lock (_gate) cpu = _fallback;
        cpu?.TrimMemory();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            (_primary as IDisposable)?.Dispose();
            _primary = null;
        }
    }

    private void SwitchToCpu(IBeatNetwork failed, Exception error)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_primary, failed)) return;
            _log.Info("GPU beat network failed, using the processor from now on: " + error.Message);
            _primary = null;
        }
        (failed as IDisposable)?.Dispose();
    }

    private IBeatNetwork Fallback()
    {
        lock (_gate) return _fallback ??= _fallbackFactory();
    }
}
