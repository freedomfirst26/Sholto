namespace Sholto.StemWorker.Weights;

/// <summary>One weight tensor: where its fp16 values sit in Meta's checkpoint and where its fp32 values go in the weights file.</summary>
public sealed record StemManifestTensor(
    string Name, string StateKey, int[] Shape, long Numel, long WeightsOffset, long Length, string Storage, long StorageOffsetElems);
