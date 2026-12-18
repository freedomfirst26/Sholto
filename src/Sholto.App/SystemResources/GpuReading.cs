namespace Sholto.App.SystemResources;

/// <summary>One reading of the GPU. <paramref name="Name"/> is the same string every time, so reading allocates nothing.</summary>
public readonly record struct GpuReading(string Name, int UtilizationPercent, int VramUsedMb, int VramTotalMb);
