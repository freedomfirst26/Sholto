namespace Sholto.App.GpuPack;

/// <summary>One library of the GPU pack and its pinned version (the same on every OS).</summary>
public sealed record GpuPackComponent(string Name, string Version);
