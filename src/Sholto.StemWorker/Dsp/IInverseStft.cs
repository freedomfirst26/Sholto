namespace Sholto.StemWorker.Dsp;

public interface IInverseStft
{
    /// <summary>A scratch sized for this transform.</summary>
    InverseStftScratch CreateScratch();

    /// <summary>demucs's <c>_ispec</c> plus the waveform branch for one source and channel: the result is left in
    /// <see cref="InverseStftScratch.Output"/>. Safe to call from several threads, each with its own scratch.</summary>
    void Compute(float[] spectrum, float[] wave, int source, int channel, InverseStftScratch scratch);
}
