namespace Sholto.App.BeatTracking.Frontend;

public interface IResamplerFactory
{
    /// <summary>The resampler from <paramref name="inputRate"/> to 22,050 Hz; built once per rate and cached.</summary>
    IResampler Create(int inputRate);
}
