namespace Sholto.App.BeatTracking.Weights;

/// <summary>Reads a beat model file. I/O only.</summary>
public interface IBeatModelFileReader
{
    byte[] Read(string path);
}
