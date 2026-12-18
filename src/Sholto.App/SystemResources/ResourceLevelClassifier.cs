using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.App.SystemResources;

/// <summary>Applies <see cref="ResourceOptions"/>: CPU above its warn or critical threshold, or available memory
/// (100 minus used) below its warn or critical threshold; the worst of the two wins.</summary>
public sealed class ResourceLevelClassifier(IOptions<ResourceOptions> options) : IResourceLevelClassifier
{
    private readonly ResourceOptions _options = options.Value;

    public ResourceLevel Classify(double cpuPercent, double memoryUsedPercent)
    {
        double available = 100.0 - memoryUsedPercent;
        if (cpuPercent > _options.CpuCriticalPercent || available < _options.MemoryAvailableCriticalPercent)
            return ResourceLevel.Critical;
        if (cpuPercent > _options.CpuWarnPercent || available < _options.MemoryAvailableWarnPercent)
            return ResourceLevel.Warning;
        return ResourceLevel.Ok;
    }
}
