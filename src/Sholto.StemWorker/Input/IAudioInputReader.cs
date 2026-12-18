namespace Sholto.StemWorker.Input;

public interface IAudioInputReader
{
    /// <summary>Decodes <paramref name="path"/> to 44.1 kHz stereo floats.</summary>
    StereoAudio Read(string path, CancellationToken ct);
}
