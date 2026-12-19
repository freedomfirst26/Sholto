using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Tests.Fakes;

/// <summary>An <see cref="ISetupConsole"/> that records every line ("heading: …", "ok: …", "info: …", "warn: …",
/// "ask: …") and answers <see cref="Confirm"/> with <see cref="Answer"/> when <see cref="CanAsk"/>, No otherwise.</summary>
public sealed class RecordingConsole : ISetupConsole
{
    private readonly List<string> _lines = [];

    /// <summary>Everything said, in order.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>Whether a person is there to answer. Default false (as under CI).</summary>
    public bool CanAsk { get; set; }

    /// <summary>The answer <see cref="Confirm"/> gives when <see cref="CanAsk"/> is true.</summary>
    public bool Answer { get; set; }

    public void Heading(string text) => _lines.Add("heading: " + text);

    public void Ok(string text) => _lines.Add("ok: " + text);

    public void Info(string text) => _lines.Add("info: " + text);

    public void Warn(string text) => _lines.Add("warn: " + text);

    public bool Confirm(string question)
    {
        _lines.Add("ask: " + question);
        return CanAsk && Answer;
    }
}
