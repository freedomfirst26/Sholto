using System.Globalization;
using System.Text.Json;
using Sholto.App.Audio;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Backends.MiniAudio.Devices;
using SoundFlow.Backends.MiniAudio.Enums;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Channels;

/// <summary>
/// Plays a tone on one channel of the controller's 4-channel output, so a listener can tell which socket each channel
/// reaches (1 master L, 2 master R, 3 phones L, 4 phones R when the endpoint passes them through). It opens the device
/// the way the app does (4 channels, F32, 48 kHz, 20 ms x 3 periods) on its own MiniAudio engine, shared mode unless
/// <c>--exclusive</c>.
/// </summary>
/// <param name="toneFactory">Builds the tone component for the chosen channel.</param>
/// <param name="output">Where the JSON result goes.</param>
public sealed class ChannelTestCommand(ISingleChannelToneFactory toneFactory, TextWriter output) : IChannelTestCommand
{
    private const int Channels = 4;
    private const uint PeriodMs = 20;
    private const uint Periods = 3;
    private const double DefaultSeconds = 3;
    private const int BadArguments = 2;

    private readonly ISingleChannelToneFactory _toneFactory = toneFactory;
    private readonly TextWriter _output = output;
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true };

    public int Run(string[] args)
    {
        int channel = 0;
        string? deviceName = null;
        double seconds = DefaultSeconds;
        bool exclusive = false;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--channel" when i + 1 < args.Length:
                    if (!int.TryParse(args[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out channel)) channel = 0;
                    break;
                case "--device" when i + 1 < args.Length:
                    deviceName = args[++i];
                    break;
                case "--seconds" when i + 1 < args.Length:
                    seconds = double.Parse(args[++i], CultureInfo.InvariantCulture);
                    break;
                case "--exclusive":
                    exclusive = true;
                    break;
                default:
                    throw new ArgumentException($"channel-test: unexpected argument '{args[i]}'");
            }
        }

        if (channel is < 1 or > Channels)
        {
            Console.Error.WriteLine("channel-test: --channel must be 1, 2, 3 or 4");
            return BadArguments;
        }

        using var engine = new MiniAudioEngine();
        engine.UpdateAudioDevicesInfo();
        var device = deviceName is null
            ? engine.PlaybackDevices.FirstOrDefault(d => ReportedChannels(d) >= Channels)
            : engine.PlaybackDevices.FirstOrDefault(d => string.Equals(d.Name, deviceName, StringComparison.OrdinalIgnoreCase));
        if (device.Name is null)
        {
            Console.Error.WriteLine(deviceName is null
                ? "channel-test: no playback device reports 4 or more channels"
                : $"channel-test: no playback device named '{deviceName}'");
            return BadArguments;
        }

        var shareMode = exclusive ? ShareMode.Exclusive : ShareMode.Shared;
        var format = new AudioFormat { SampleRate = AudioFileDecoder.TargetSampleRate, Channels = Channels, Format = SampleFormat.F32 };
        var config = new MiniAudioDeviceConfig
        {
            PeriodSizeInMilliseconds = PeriodMs,
            Periods = Periods,
            Playback = new DeviceSubConfig { ShareMode = shareMode },
        };

        using var playback = engine.InitializePlaybackDevice(device, format, config);
        playback.MasterMixer.AddComponent(_toneFactory.Create(engine, format, channel - 1));
        playback.Start();
        _output.WriteLine(JsonSerializer.Serialize(
            new { device = device.Name, channel, openedChannels = Channels, shareMode = shareMode.ToString() }, _json));
        Thread.Sleep(TimeSpan.FromSeconds(seconds));
        playback.Stop();
        return 0;
    }

    private int ReportedChannels(DeviceInfo device) =>
        device.SupportedDataFormats is { } formats && formats.Length > 0 ? formats.Max(f => (int)f.Channels) : 0;
}
