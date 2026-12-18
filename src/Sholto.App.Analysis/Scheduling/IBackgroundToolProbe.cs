namespace Sholto.App.Analysis.Scheduling;

/// <summary>Which scheduling helpers this machine has.</summary>
public interface IBackgroundToolProbe
{
    /// <summary>Whether the named program (<c>chrt</c>, <c>ionice</c>, <c>systemd-run</c>) is on the PATH.</summary>
    bool Has(string program);

    /// <summary>Whether <c>systemd-run --user --scope</c> works for this user right now.</summary>
    bool CanRunUserScope();
}
