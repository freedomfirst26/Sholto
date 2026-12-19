using NAudio.CoreAudioApi;

namespace Sholto.App.Audio.Output;

/// <summary>Reads a render endpoint's shared-mode mix format through WASAPI: the first active render endpoint whose
/// friendly name equals the device name (ignoring case). Windows only; anywhere else, and on any failure, it gives null.
/// The constructor makes no native call.</summary>
public sealed class WasapiEndpointFormatProbe(IChannelMaskReader masks) : IEndpointFormatProbe
{
    private readonly IChannelMaskReader _masks = masks;

    public EndpointFormat? Probe(string deviceName)
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (device)
                {
                    if (!string.Equals(device.FriendlyName, deviceName, StringComparison.OrdinalIgnoreCase)) continue;
                    using var client = device.AudioClient;
                    var mix = client.MixFormat;
                    return new EndpointFormat(mix.Channels, mix.SampleRate, _masks.Read(mix));
                }
            }
            return null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
