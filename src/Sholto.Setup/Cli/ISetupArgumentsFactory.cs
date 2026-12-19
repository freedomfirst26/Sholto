using Sholto.App.Setup;

namespace Sholto.Setup.Cli;

/// <summary>Reads sholto-setup's command line into a <see cref="SetupRequest"/>.</summary>
public interface ISetupArgumentsFactory
{
    /// <summary>The request <paramref name="args"/> ask for. No verb means <see cref="SetupVerb.Deps"/> when this
    /// program sits beside Sholto (<paramref name="besideSholto"/>), else <see cref="SetupVerb.Install"/>.
    /// <c>--dir</c> beats <paramref name="sholtoDir"/> (the <c>SHOLTO_DIR</c> variable). Throws
    /// <see cref="SetupUsageException"/> with a one-line reason when the line cannot be read.</summary>
    SetupRequest Create(IReadOnlyList<string> args, bool besideSholto, string? sholtoDir);
}
