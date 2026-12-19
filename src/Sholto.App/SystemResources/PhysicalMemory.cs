namespace Sholto.App.SystemResources;

/// <summary>The computer's physical memory, as Windows' <c>GlobalMemoryStatusEx</c> reports it.</summary>
/// <param name="Total">Installed physical memory, in bytes.</param>
/// <param name="Available">Physical memory available to programs, in bytes.</param>
public readonly record struct PhysicalMemory(ulong Total, ulong Available);
