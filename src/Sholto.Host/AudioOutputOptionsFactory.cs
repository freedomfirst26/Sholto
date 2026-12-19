using Sholto.App.Audio;
using SoundFlow.Backends.MiniAudio.Enums;

namespace Sholto.Host;

/// <summary>Builds the <see cref="AudioOutputOptions"/>: the defaults, with the period replaced by <c>SHOLTO_AUDIO_PERIOD_MS</c>
/// when that is a whole number from 5 to 200, and, on Windows only, the share mode set to exclusive when
/// <c>SHOLTO_AUDIO_SHARE_MODE</c> is <c>exclusive</c> (any case). Called once, from <see cref="SholtoOptions"/>.</summary>
public sealed class AudioOutputOptionsFactory(Func<string, string?> env, bool windows) : IAudioOutputOptionsFactory
{
    private readonly Func<string, string?> _env = env;
    private readonly bool _windows = windows;

    public AudioOutputOptions Create()
    {
        var options = new AudioOutputOptions();
        if (int.TryParse(_env("SHOLTO_AUDIO_PERIOD_MS"), out var ms) && ms is >= 5 and <= 200) options.PeriodMs = ms;
        if (_windows && string.Equals(_env("SHOLTO_AUDIO_SHARE_MODE"), "exclusive", StringComparison.OrdinalIgnoreCase))
            options.ShareMode = ShareMode.Exclusive;
        return options;
    }
}
