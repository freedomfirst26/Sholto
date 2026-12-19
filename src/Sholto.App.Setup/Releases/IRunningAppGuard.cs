namespace Sholto.App.Setup.Releases;

/// <summary>Refuses to replace files under a running Sholto (rather than kill it).</summary>
public interface IRunningAppGuard
{
    /// <summary>True when a Sholto started from <see cref="InstallLayout.AppDir"/> (or a folder under it) is running.</summary>
    bool IsRunningFrom(InstallLayout layout);
}
