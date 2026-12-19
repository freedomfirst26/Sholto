namespace Sholto.App.Setup.Verification;

/// <summary>Runs the stem worker's own self-test: a file existing does not prove the tool works.</summary>
public interface IStemSelfTest
{
    /// <summary>Separates a short generated clip with the stem worker in <paramref name="appDir"/>.</summary>
    SelfTestResult Run(string appDir);
}
