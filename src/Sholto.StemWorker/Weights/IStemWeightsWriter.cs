namespace Sholto.StemWorker.Weights;

public interface IStemWeightsWriter
{
    /// <summary>Converts Meta's checkpoint to the fp32 weights file the graph expects, tensor by tensor from the zip entries
    /// (no pickle is read), checks the result against the manifest and moves it into place.</summary>
    void Write(string checkpointPath, StemManifest manifest, string destination);
}
