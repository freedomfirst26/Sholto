namespace Sholto.App.Audio.Output;

/// <summary>The probe off Windows: there is no WASAPI endpoint to read, so every name is unknown.</summary>
public sealed class NoEndpointFormatProbe : IEndpointFormatProbe
{
    public EndpointFormat? Probe(string deviceName) => null;
}
