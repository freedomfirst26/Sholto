namespace Sholto.StemWorker.Weights;

public interface IStemModelPreparer
{
    /// <summary>True when the generated weights file is already in place (nothing to download).</summary>
    bool WeightsPresent();

    /// <summary>Makes sure the graph and its weights are ready, downloading and converting Meta's checkpoint on first use.
    /// Returns the path of the graph to load.</summary>
    string EnsureReady(CancellationToken ct);
}
