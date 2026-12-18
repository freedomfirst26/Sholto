using Sholto.App.Audio.Scheduling;

namespace Sholto.Host;

/// <summary>Builds the <see cref="AudioPriorityOptions"/>: on, unless <c>SHOLTO_AUDIO_PRIORITY</c> is exactly <c>0</c>
/// (the A/B baseline). Called once, from <see cref="SholtoOptions"/>.</summary>
public sealed class AudioPriorityOptionsFactory(Func<string, string?> env) : IAudioPriorityOptionsFactory
{
    private readonly Func<string, string?> _env = env;

    public AudioPriorityOptions Create() => new() { Enabled = _env("SHOLTO_AUDIO_PRIORITY") != "0" };
}
