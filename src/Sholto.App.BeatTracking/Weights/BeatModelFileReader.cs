namespace Sholto.App.BeatTracking.Weights;

public sealed class BeatModelFileReader : IBeatModelFileReader
{
    public byte[] Read(string path) => File.ReadAllBytes(path);
}
