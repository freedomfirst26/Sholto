namespace Sholto.App.Audio.Output;

/// <summary>Reads the mix format of the playback endpoint a device name refers to.</summary>
public interface IEndpointFormatProbe
{
    /// <summary>The endpoint's mix format, or null when no endpoint has that name or it cannot be read. Never throws.</summary>
    EndpointFormat? Probe(string deviceName);
}
