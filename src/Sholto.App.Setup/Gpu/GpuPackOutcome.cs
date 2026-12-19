namespace Sholto.App.Setup.Gpu;

/// <summary>How a GPU pack install ended. None of these fails the setup: without the pack stems run on the CPU.</summary>
public enum GpuPackOutcome
{
    /// <summary>Not attempted (<c>--no-gpu</c>, no NVIDIA GPU, or a driver too old).</summary>
    Skipped,

    /// <summary>The pinned pack was already in place.</summary>
    AlreadyInstalled,

    /// <summary>The pinned pack was downloaded and installed.</summary>
    Installed,

    /// <summary>A download, checksum or unpack failed; the old pack, if any, is untouched.</summary>
    Failed,
}
