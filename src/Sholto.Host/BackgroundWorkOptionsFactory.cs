using Sholto.App.Analysis.Scheduling;

namespace Sholto.Host;

/// <summary>Builds the <see cref="BackgroundWorkOptions"/>: on, unless <c>SHOLTO_BACKGROUND_PRIORITY</c> is exactly <c>0</c>
/// (the A/B baseline: analysis runs at normal priority and is never paused). Called once, from <see cref="SholtoOptions"/>.</summary>
public sealed class BackgroundWorkOptionsFactory(Func<string, string?> env) : IBackgroundWorkOptionsFactory
{
    private readonly Func<string, string?> _env = env;

    public BackgroundWorkOptions Create() => new() { Enabled = _env("SHOLTO_BACKGROUND_PRIORITY") != "0" };
}
