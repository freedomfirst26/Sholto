namespace Sholto.App.Setup.Releases;

/// <summary>Says where Sholto is (or will be) installed.</summary>
public interface IInstallLayoutFactory
{
    /// <summary>The layout under <paramref name="dir"/>, or under this OS's default install folder when it is null.</summary>
    InstallLayout Create(string? dir);
}
