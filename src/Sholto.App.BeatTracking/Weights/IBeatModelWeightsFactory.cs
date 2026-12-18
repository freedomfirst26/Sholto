using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Weights;

public interface IBeatModelWeightsFactory
{
    /// <summary>Parses a .sbm file (magic SHBM, version 1, JSON header, 64-byte aligned float32 data), checks its
    /// SHA-256 against <paramref name="expectedSha256"/> (skipped when empty) and every tensor shape, packs the
    /// linear layers and folds BatchNorm. Throws <see cref="InvalidDataException"/> naming what is wrong.</summary>
    BeatModelWeights Create(byte[] file, string expectedSha256);
}
