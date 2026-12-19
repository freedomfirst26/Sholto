using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Tests.Output;

/// <summary>An endpoint probe that answers every name with one fixed format (or null).</summary>
public sealed class FakeEndpointFormatProbe(EndpointFormat? endpoint) : IEndpointFormatProbe
{
    private readonly EndpointFormat? _endpoint = endpoint;

    public EndpointFormat? Probe(string deviceName) => _endpoint;
}
