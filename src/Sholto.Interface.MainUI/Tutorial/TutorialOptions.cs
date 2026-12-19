namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Tour settings, supplied via <c>IOptions&lt;TutorialOptions&gt;</c>. Defaults live here.</summary>
public sealed class TutorialOptions
{
    /// <summary>Offer the tour by itself once the startup questions are over, when no progress is saved.</summary>
    public bool OfferOnFirstRun { get; set; } = true;

    /// <summary>How long a try step shows its green check before moving on, in milliseconds.</summary>
    public int TryStepAdvanceDelayMs { get; set; } = 700;
}
