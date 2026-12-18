namespace Sholto.App.Audio.Dropouts;

/// <summary>Reads a pw-top line: <c>R 158 240 48000 21.4us 8.6us 0.01 0.00 35 S24LE 4 48000 + Sholto</c>. Columns are state, id,
/// quantum, rate, wait, busy, W/Q, B/Q, ERR, an optional format, an optional "+" and the name (the last word).</summary>
public sealed class PwTopRowFactory : IPwTopRowFactory
{
    private const int ErrColumn = 8;
    private const int MinimumColumns = 10;

    public PwTopRow? Create(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < MinimumColumns) return null;
        if (!int.TryParse(words[1], out var id) || !int.TryParse(words[ErrColumn], out var errors)) return null;
        return new PwTopRow(id, words[^1], errors, words[^2] == "+");
    }

    public bool IsHeader(string line)
    {
        var words = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        return words.Length >= 2 && words[0] == "S" && words[1] == "ID";
    }
}
