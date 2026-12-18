using System.Diagnostics;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Builds the process start for an analysis child so that it runs at the lowest CPU and IO priority and with a
/// capped number of numeric-library threads. The caller sets redirection and starts it.</summary>
public interface IBackgroundCommandFactory
{
    ProcessStartInfo Create(string fileName, IReadOnlyList<string> arguments);
}
