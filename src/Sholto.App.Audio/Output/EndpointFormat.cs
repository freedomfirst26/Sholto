namespace Sholto.App.Audio.Output;

/// <summary>An output endpoint's shared-mode mix format: its channel count, sample rate and speaker mask
/// (WAVEFORMATEXTENSIBLE <c>dwChannelMask</c>; 0 when the format carries no positions).</summary>
public sealed record EndpointFormat(int Channels, int SampleRate, uint ChannelMask);
