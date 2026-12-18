namespace Sholto.Data;

/// <summary>Where a deck's stem separation has got to, for the status chip that stands in for the stem chips.</summary>
public enum StemsState
{
    /// <summary>No stem run is tracked for this track (nothing loaded, or a load that does not separate).</summary>
    None,
    /// <summary>Wanted, not started: behind basic analysis on the CPU, or behind the other deck's run.</summary>
    Queued,
    /// <summary>The worker is separating the track.</summary>
    Separating,
    /// <summary>Separated; the stem files are being decoded and the vocal map built.</summary>
    Loading,
    /// <summary>Stems have landed on the deck (the stem chips take over).</summary>
    Ready,
    /// <summary>The run failed.</summary>
    Failed,
    /// <summary>The stem worker is not installed, so this track will not get stems.</summary>
    NotInstalled,
}
