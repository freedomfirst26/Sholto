using Sholto.Data;

namespace Sholto.App.Performance;

/// <summary>Magnetic beat-snap: link state, the snap factor, and the engaged, release, quantize state machine.</summary>
public interface IMagnetSnap
{
    /// <summary>Raised whenever the link between the decks changes: Off, Eligible (tempos match) or Locked (snapped and holding).</summary>
    event Action<MagnetLink>? LinkChanged;

    /// <summary>0..1: 1 when both decks are playing and their nearest downbeats are in phase, 0 when out of
    /// the magnetic window or when the BPMs are not eligible.</summary>
    double Factor();

    /// <summary>True while a snapped lock is being held: the follower deck is slaved to the leader's tempo and its bar phase is kept at about 0.</summary>
    bool IsLocked { get; }

    /// <summary>Publish eligibility, run the engaged, release, quantize state machine, and push each deck's
    /// MagneticGlowSec. Reads the factor itself.</summary>
    void Update();

    /// <summary>BEAT SYNC: match <paramref name="deck"/>'s tempo to the other deck and phase-align its grid to
    /// the other deck's. False when either deck has no analysis, one is scratching, or a tempo is unknown.</summary>
    bool SyncTo(int deck);
}
