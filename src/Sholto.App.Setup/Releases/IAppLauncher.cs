namespace Sholto.App.Setup.Releases;

/// <summary>Starts the installed Sholto.</summary>
public interface IAppLauncher
{
    /// <summary>Starts <see cref="InstallLayout.AppExecutable"/> in <see cref="InstallLayout.AppDir"/> and returns at once.</summary>
    void Launch(InstallLayout layout);
}
