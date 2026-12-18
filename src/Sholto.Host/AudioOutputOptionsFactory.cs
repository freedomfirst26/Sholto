using Sholto.App.Audio;

namespace Sholto.Host;

/// <summary>Builds the <see cref="AudioOutputOptions"/>: the defaults, with the period replaced by <c>SHOLTO_AUDIO_PERIOD_MS</c>
/// when that is a whole number from 5 to 200. Called once, from <see cref="SholtoOptions"/>.</summary>
public sealed class AudioOutputOptionsFactory(Func<string, string?> env) : IAudioOutputOptionsFactory
{
    private readonly Func<string, string?> _env = env;

    public AudioOutputOptions Create()
    {
        var options = new AudioOutputOptions();
        if (int.TryParse(_env("SHOLTO_AUDIO_PERIOD_MS"), out var ms) && ms is >= 5 and <= 200) options.PeriodMs = ms;
        return options;
    }
}
