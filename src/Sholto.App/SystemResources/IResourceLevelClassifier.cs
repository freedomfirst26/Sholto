using Sholto.Data;

namespace Sholto.App.SystemResources;

/// <summary>Turns an averaged CPU and memory reading into a <see cref="ResourceLevel"/>.</summary>
public interface IResourceLevelClassifier
{
    /// <summary>The worse of the CPU level and the memory level.</summary>
    ResourceLevel Classify(double cpuPercent, double memoryUsedPercent);
}
