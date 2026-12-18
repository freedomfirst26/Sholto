namespace Sholto.App.SystemResources;

/// <summary>One reading of the whole computer's load.</summary>
/// <param name="CpuPercent">CPU use since the previous reading, 0 to 100.</param>
/// <param name="MemoryUsedPercent">Memory not available to programs, 0 to 100.</param>
public readonly record struct ResourceSample(double CpuPercent, double MemoryUsedPercent);
