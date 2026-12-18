namespace Sholto.Interface.MainUI;

/// <summary>How audio dropouts are shown, supplied via <c>IOptions&lt;DropoutDisplayOptions&gt;</c>: the top-bar tear icon. Defaults live here.</summary>
public sealed class DropoutDisplayOptions
{
    /// <summary>How long the icon stays lit red after a dropout.</summary>
    public TimeSpan FlashDuration { get; set; } = TimeSpan.FromSeconds(1.5);

    /// <summary>The count badge and tooltip count the dropouts of this long a window.</summary>
    public TimeSpan CountWindow { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>How often the icon re-checks its flash and count while a dropout is recent.</summary>
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromMilliseconds(250);}
