namespace Sholto.App.Setup.Gpu;

/// <summary>Installs the optional GPU pack (CUDA, cuDNN and the ONNX Runtime CUDA provider) for stems and beats.</summary>
public interface IGpuPackInstaller
{
    /// <summary>Installs the pinned pack unless <paramref name="skip"/> or it is already in place.</summary>
    Task<GpuPackOutcome> InstallAsync(bool skip, CancellationToken ct);

    /// <summary>One line on the installed pack, for verify.</summary>
    string Status();
}
