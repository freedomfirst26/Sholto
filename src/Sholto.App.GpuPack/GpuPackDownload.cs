namespace Sholto.App.GpuPack;

/// <summary>One pinned file of the GPU pack for one OS: where it is downloaded from and its SHA-256 (64 lowercase hex).</summary>
public sealed record GpuPackDownload(string Name, Uri Url, string Sha256);
