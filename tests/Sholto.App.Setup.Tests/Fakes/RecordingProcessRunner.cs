using Sholto.App.Setup.Processes;

namespace Sholto.App.Setup.Tests.Fakes;

/// <summary>An <see cref="IProcessRunner"/> that starts nothing: it records each call as "file arg1 arg2" in
/// <see cref="Calls"/> and returns the result scripted for that file name, or exit 0 with no output.</summary>
public sealed class RecordingProcessRunner : IProcessRunner
{
    private readonly List<string> _calls = [];
    private readonly Dictionary<string, ProcessResult?> _results = new(StringComparer.Ordinal);

    /// <summary>Every call, in order, as "file arg1 arg2".</summary>
    public IReadOnlyList<string> Calls => _calls;

    /// <summary>Scripts what running <paramref name="fileName"/> returns. A null result means it could not be started.</summary>
    public void Script(string fileName, ProcessResult? result) => _results[fileName] = result;

    /// <summary>Scripts the exit code of <paramref name="fileName"/>, with no output.</summary>
    public void Script(string fileName, int? exitCode) => _results[fileName] = new ProcessResult(exitCode, "");

    /// <summary>Scripts <paramref name="fileName"/> as a program that cannot be started.</summary>
    public void Missing(string fileName) => _results[fileName] = null;

    public int? RunInteractive(string fileName, IReadOnlyList<string> arguments)
    {
        Record(fileName, arguments);
        return _results.TryGetValue(fileName, out var result) ? result?.ExitCode : 0;
    }

    public ProcessResult? Capture(string fileName, IReadOnlyList<string> arguments, TimeSpan timeout)
    {
        Record(fileName, arguments);
        return _results.TryGetValue(fileName, out var result) ? result : new ProcessResult(0, "");
    }

    private void Record(string fileName, IReadOnlyList<string> arguments) =>
        _calls.Add(arguments.Count == 0 ? fileName : fileName + " " + string.Join(" ", arguments));
}
