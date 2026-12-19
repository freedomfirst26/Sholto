namespace Sholto.App.Setup.Dependencies;

/// <summary>Installs the tools the app needs at run time (ffmpeg, and the Linux libraries).</summary>
public interface IRuntimeDependencies
{
    /// <summary>Installs what is missing. True when ffmpeg is then findable the way the app finds it.</summary>
    bool Install();
}
