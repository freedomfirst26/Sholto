namespace Sholto.App.Setup;

/// <summary>The process exit codes of sholto-setup. Protocol facts, so consts.</summary>
public sealed class SetupExitCodes
{
    /// <summary>Everything required succeeded (optional steps such as the GPU pack may still have been skipped or failed).</summary>
    public const int Ok = 0;

    /// <summary>A required step failed.</summary>
    public const int Failed = 1;

    /// <summary>The command line could not be understood.</summary>
    public const int Usage = 2;
}
