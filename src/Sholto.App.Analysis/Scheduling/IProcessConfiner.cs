using System.Diagnostics;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>Lowers a background child process (an analysis tool) so it does not compete with the decks.
/// Windows has no exec wrapper, so a background process is lowered after it starts; Linux's wrappers
/// already did it, so Linux composes <see cref="NoProcessConfiner"/>.</summary>
public interface IProcessConfiner
{
    /// <summary>Confines <paramref name="process"/>. Called right after <see cref="Process.Start()"/>; the
    /// result is disposed once the caller is finished with the process.</summary>
    IDisposable Confine(Process process);
}
