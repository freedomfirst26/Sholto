namespace Sholto.StemWorker.Weights;

/// <summary>What the shipped manifest says about the checkpoint, the generated weights file and the graph.</summary>
public sealed record StemManifest(
    string Source, string SourceSha256, long SourceBytes, long WeightsBytes, string WeightsSha256, string GraphSha256,
    IReadOnlyList<StemManifestTensor> Tensors);
