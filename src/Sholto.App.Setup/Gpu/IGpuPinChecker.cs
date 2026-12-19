using Sholto.App.GpuPack;

namespace Sholto.App.Setup.Gpu;

/// <summary>Checks that every GPU pack pin for one OS still downloads and matches its checksum.</summary>
public interface IGpuPinChecker
{
    /// <summary>True when every pin for <paramref name="os"/> resolved and matched.</summary>
    Task<bool> CheckAsync(GpuPackOs os, CancellationToken ct);
}
