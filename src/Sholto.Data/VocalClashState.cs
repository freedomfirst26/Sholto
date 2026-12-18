namespace Sholto.Data;

/// <summary>How the two decks' vocals relate over the coming bars. None: nothing ahead (or not both playing). Unknown: a playing deck has no vocal map. Potential: a clash ahead but one side's vocal is silenced. Ahead: audible clash in more than the "soon" window. Soon: audible clash within it. Now: both audible vocals overlap this moment.</summary>
public enum VocalClashState
{
    None,
    Unknown,
    Potential,
    Ahead,
    Soon,
    Now,
}
