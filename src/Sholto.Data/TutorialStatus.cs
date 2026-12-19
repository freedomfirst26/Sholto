namespace Sholto.Data;

/// <summary>Where the DJ is with the first-run tour (see <see cref="TutorialProgress"/>).</summary>
public enum TutorialStatus
{
    /// <summary>Never started, or the saved value could not be read.</summary>
    NotStarted,

    /// <summary>Started and paused or interrupted; <see cref="TutorialProgress.StepId"/> is where to resume.</summary>
    InProgress,

    /// <summary>Every essential chapter is done.</summary>
    Finished,

    /// <summary>The DJ said "Not now" to the welcome: the tour is never offered by itself again.</summary>
    Declined,
}
