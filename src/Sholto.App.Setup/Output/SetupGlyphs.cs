namespace Sholto.App.Setup.Output;

/// <summary>The marks <see cref="SetupConsole"/> puts before a line: <c>✓ · ✗</c> on Linux, <c>[ok] - [x]</c> on
/// Windows (the classic console's font has no tick). Chosen by the setup's composition root.</summary>
/// <param name="Ok">Before a line that says something succeeded.</param>
/// <param name="Info">Before a line of plain information.</param>
/// <param name="Warn">Before a line that says something failed or needs attention.</param>
public sealed record SetupGlyphs(string Ok, string Info, string Warn);
