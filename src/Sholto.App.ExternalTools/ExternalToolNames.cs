namespace Sholto.App.ExternalTools;

/// <summary>
/// The executable name of every arm's-length tool Sholto launches, written once.
///
/// Why this exists: the names were scattered — "ffmpeg" appeared twice on a single line in
/// <c>FfmpegDecodeStrategy</c> (once to resolve, once as the fallback). A rename or a platform-specific
/// suffix had to be applied in several places, and missing one is silent — the tool simply isn't found.
///
/// Nothing but consts lives here — which tools exist (<see cref="ExternalToolCatalog"/>), where to
/// find them, and what to do with each is <see cref="ExternalToolOptions"/> and the
/// composition root's job, not this type's.
///
/// <para><b>Windows:</b> these are bare names with no <c>.exe</c> suffix.</para>
///
/// <para><c>pactl</c> and <c>pw-link</c> are deliberately absent: <c>PipeWireRouter</c>
/// still runs them through its own private helpers, and folding it into this layer
/// changes argument quoting on the audio path, so it is a separate follow-up.</para>
/// </summary>
public static class ExternalToolNames
{
    /// <summary>Stem separation (drums / vocals / bass / other): the bundled <c>sholto-stems</c> worker, found beside the
    /// Sholto executable. Optional.</summary>
    public const string StemWorker = "sholto-stems";

    /// <summary>Audio transcoding — the M4A/AAC decode path, and test-signal generation
    /// for the installer's health check. Not run through
    /// <see cref="ExternalToolRunner"/>: it is a streaming decoder whose stdout is
    /// consumed as a live pipe.</summary>
    public const string Ffmpeg = "ffmpeg";

    /// <summary>The installer and updater: the bundled <c>sholto-setup</c>, found beside the Sholto executable and also
    /// published as its own release asset. The app points at it for installing tools and the GPU pack.</summary>
    public const string Setup = "sholto-setup";
}
