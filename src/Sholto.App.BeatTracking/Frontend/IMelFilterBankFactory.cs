namespace Sholto.App.BeatTracking.Frontend;

public interface IMelFilterBankFactory
{
    /// <summary>Slaney-scale triangles (no area normalisation) between <paramref name="minHz"/> and <paramref name="maxHz"/>.</summary>
    MelFilterBank Create(int mels, int fftSize, int sampleRate, double minHz, double maxHz);
}
