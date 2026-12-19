namespace Sholto.App.Setup.Paths;

/// <summary>Edits the raw text of a Windows PATH value (entries split by <c>;</c>, <c>%VARIABLES%</c> unexpanded), the
/// way install-deps.ps1's <c>Add-SholtoUserPath</c> did. Pure string work, so it runs on any OS.</summary>
public sealed class UserPathEntries
{
    private const char Separator = ';';

    /// <summary>The new raw value with <paramref name="folder"/> appended, or null when an entry already names it
    /// (after <c>%VAR%</c> expansion, ignoring case and a trailing <c>\</c>). Other entries are kept as written.</summary>
    public string? WithFolder(string raw, string folder)
    {
        var entries = raw.Split(Separator, StringSplitOptions.RemoveEmptyEntries);
        var wanted = Normalise(folder);
        if (entries.Any(entry => string.Equals(Normalise(Environment.ExpandEnvironmentVariables(entry)), wanted,
                StringComparison.OrdinalIgnoreCase)))
            return null;
        return string.Join(Separator, entries.Append(folder));
    }

    private string Normalise(string entry) => entry.Trim().TrimEnd('\\');
}
