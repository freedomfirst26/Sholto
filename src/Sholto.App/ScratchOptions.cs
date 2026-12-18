namespace Sholto.App;

/// <summary>Platter feel: every number that decides how the DDJ-FLX4 jog wheel
/// scrubs, scratches and brakes, supplied via the standard
/// <c>IOptions&lt;ScratchOptions&gt;</c> pipeline like <see cref="MagnetismOptions"/>.
/// Defaults live here so tuning is one edit in one place; nothing in the
/// orchestrator carries its own magic numbers for the wheel.
///
/// Rates are multiples of normal playback speed (1.0 = forward at the deck's
/// tempo, negative = reverse).</summary>
public sealed class ScratchOptions
{
    // --- Seek (jog) ------------------------------------------------------------

    /// <summary>Track-seconds moved per top-platter tick when the platter is
    /// used as a seek (Shift fast-search, or a deck that can't scratch yet).</summary>
    public double TopPlatterSecsPerTick { get; set; } = 0.05;

    /// <summary>Track-seconds moved per side-ring tick. The side ring is the
    /// slow, precise nudge; the top platter is the fast one.</summary>
    public double SideRingSecsPerTick { get; set; } = 0.00125;

    // --- Scratch (hand on the platter) -------------------------------------------

    /// <summary>Ticks the FLX4 top (touch) surface reports per full platter revolution.</summary>
    public int PlatterTicksPerRevolution { get; set; } = 2048;

    /// <summary>Seconds of audio one platter revolution moves: a 33⅓ rpm record turns once in 1.8 s. With
    /// <see cref="PlatterTicksPerRevolution"/> this fixes the mapping 1:1 and unamplified: one platter turn is
    /// one virtual-vinyl turn.</summary>
    public double VinylRevolutionSeconds { get; set; } = 60.0 / (100.0 / 3.0);

    /// <summary>Scratch sensitivity, derived, not tuned: track-seconds of audio per top-platter tick
    /// (<see cref="VinylRevolutionSeconds"/> ÷ <see cref="PlatterTicksPerRevolution"/>, about 0.00088),
    /// turned into a playback rate (accumulated seconds ÷ elapsed wall time).</summary>
    public double ScratchSecsPerTick => VinylRevolutionSeconds / PlatterTicksPerRevolution;

    /// <summary>No tick for this long → the hand has left the platter.</summary>
    public double ReleaseIdleMs { get; set; } = 80;

    /// <summary>Low-pass on the raw tick velocity. Ticks land in bursts at the
    /// controller's poll rate and are flushed once per 60 Hz frame, so the raw
    /// velocity stair-steps; a short smoothing hides that without adding lag.</summary>
    public double SmoothingTauSec { get; set; } = 0.02;

    // --- Release ----------------------------------------------------------------------

    /// <summary>After the hand lifts while the platter is still spinning, keep following its real ticks (playback stays
    /// suspended) until it settles, instead of resuming playback at once. Off restores the immediate release.</summary>
    public bool FollowPlatterAfterRelease { get; set; } = true;

    /// <summary>Released-platter follow ends once the smoothed speed is within this fraction of the deck's forward
    /// play speed (0.10 = plus or minus 10 percent).</summary>
    public double FollowForwardBand { get; set; } = 0.10;

    /// <summary>Released-platter follow ends once the smoothed speed magnitude falls below this (platter has stopped).</summary>
    public double FollowStopSpeed { get; set; } = 0.05;

    /// <summary>How long the smoothed speed must stay in the forward band or below the stop speed before playback is handed back.</summary>
    public double FollowSettleSec { get; set; } = 0.04;

    /// <summary>Tempo used by the Glance view to turn beats into seconds when the track has no analysed BPM.</summary>
    public double FallbackBpm { get; set; } = 120.0;

    /// <summary>Vinyl brake only: below this speed-gap to rest, the brake switches from
    /// constant friction to an exponential glide, so it draws out instead of stopping on a dime.</summary>
    public double CoastKnee { get; set; } = 2.0;

    /// <summary>Time constant of the vinyl brake's dying tail.</summary>
    public double CoastTailTauSec { get; set; } = 0.175;

    // --- Diagnostics and recency ---------------------------------------------------

    /// <summary>Prints per-frame scratch velocity and play position,
    /// so the platter's actual motion (and any position jumps) are visible in the log. The Host sets it from the
    /// SHOLTO_SCRATCH_LOG=1 environment variable.</summary>
    public bool Log { get; set; } = false;

    /// <summary>How recently a jog event must have arrived for a deck to count as
    /// "actively being adjusted right now" (the IsScrubbing window, and the
    /// both-decks-jogging check the magnet uses).</summary>
    public TimeSpan ActiveJogWindow { get; set; } = TimeSpan.FromMilliseconds(250);

    // --- Brake ----------------------------------------------------------------------

    /// <summary>How long the vinyl brake (pause while playing) takes to spin a
    /// deck at unity down to a stop.</summary>
    public double BrakeSeconds { get; set; } = 0.45;
}
