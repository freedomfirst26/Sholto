namespace Sholto.App.Setup;

/// <summary>What sholto-setup was asked to do: the first word on its command line.</summary>
public enum SetupVerb
{
    /// <summary>Download a release, replace the app folder, install everything it needs, self-test, launch.</summary>
    Install,

    /// <summary>Install the runtime tools and the GPU pack for the app already in place.</summary>
    Deps,

    /// <summary>Check an installed app: tools findable, GPU pack status, self-test.</summary>
    Verify,

    /// <summary>Check every GPU pack pin (URL and checksum) still resolves.</summary>
    CheckPins,

    /// <summary>Print the usage text.</summary>
    Help,
}
