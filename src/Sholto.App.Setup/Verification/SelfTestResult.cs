namespace Sholto.App.Setup.Verification;

/// <summary>How a self-test went.</summary>
/// <param name="Ok">True when the tool worked for real.</param>
/// <param name="Detail">A short line naming what was tested and, when it failed, why.</param>
public sealed record SelfTestResult(bool Ok, string Detail);
