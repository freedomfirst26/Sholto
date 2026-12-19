namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Timings of the guide's spotlight, ring and pointer, supplied via <c>IOptions&lt;GuideOptions&gt;</c>.
/// Defaults live here.</summary>
public sealed class GuideOptions
{
    /// <summary>One pulse of the ring and one bob of the pointer, in milliseconds.</summary>
    public int PulsePeriodMs { get; set; } = 1100;

    /// <summary>How long the spotlight takes to fade in or out, in milliseconds.</summary>
    public int FadeMs { get; set; } = 180;
}
