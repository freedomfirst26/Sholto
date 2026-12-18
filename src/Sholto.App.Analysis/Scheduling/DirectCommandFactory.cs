using System.Diagnostics;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>The command exactly as given: no wrapper, no environment. The default where nothing says otherwise.</summary>
public sealed class DirectCommandFactory : IDirectCommandFactory
{
    public ProcessStartInfo Create(string fileName, IReadOnlyList<string> arguments)
    {
        var psi = new ProcessStartInfo(fileName);
        foreach (var arg in arguments) psi.ArgumentList.Add(arg);
        return psi;
    }
}
