namespace Sholto.App.Setup.Releases;

/// <summary>Downloads a release archive and puts its files in the app folder.</summary>
public interface IAppFolderInstaller
{
    /// <summary>Installs <paramref name="asset"/> into <paramref name="layout"/>. Returns false, having said why and
    /// with the old app untouched, when the download or the archive is bad. Removes the version file before it changes
    /// anything, so an interrupted update is redone by the next run.</summary>
    Task<bool> InstallAsync(ReleaseAsset asset, InstallLayout layout, CancellationToken ct);
}
