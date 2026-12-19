using Sholto.App.ExternalTools;

namespace Sholto.App.Setup.Tests.Dependencies;

/// <summary>An <see cref="IExternalToolFinder"/> that finds only the tools it was given, at the paths given.</summary>
public sealed class StubToolFinder : IExternalToolFinder
{
    private readonly Dictionary<string, string> _tools = new(StringComparer.Ordinal);

    /// <summary>Makes <paramref name="name"/> findable at <paramref name="path"/>.</summary>
    public StubToolFinder With(string name, string path)
    {
        _tools[name] = path;
        return this;
    }

    public string? Locate(string name) => _tools.GetValueOrDefault(name);
}
