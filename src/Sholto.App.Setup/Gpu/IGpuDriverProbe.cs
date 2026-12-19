namespace Sholto.App.Setup.Gpu;

/// <summary>Finds the NVIDIA driver on this machine.</summary>
public interface IGpuDriverProbe
{
    /// <summary>The driver's major version (580 for 580.95.05), or null when there is no NVIDIA driver.</summary>
    int? MajorVersion();
}
