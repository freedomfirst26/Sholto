namespace Sholto.Host.Platform;

/// <summary>Chooses every OS-dependent service for one platform, in one place.</summary>
public interface IPlatformServicesFactory
{
    PlatformServices Create(PlatformKind kind);
}
