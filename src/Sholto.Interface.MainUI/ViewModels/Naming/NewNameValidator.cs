using System.Text.RegularExpressions;

namespace Sholto.Interface.MainUI.ViewModels.Naming;

/// <inheritdoc cref="INewNameValidator"/>
public sealed class NewNameValidator : INewNameValidator
{
    private readonly Regex _whitespaceRun = new(@"\s+", RegexOptions.Compiled);

    public int MaxLength => 100;

    public NewNameCheck Check(string? raw, IEnumerable<string> existing)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new NewNameCheck(null, NewNameProblem.Empty);
        var name = _whitespaceRun.Replace(raw.Trim(), " ");
        if (name.Length > MaxLength) return new NewNameCheck(null, NewNameProblem.TooLong);
        if (existing.Any(e => string.Equals(e.Trim(), name, StringComparison.OrdinalIgnoreCase)))
            return new NewNameCheck(null, NewNameProblem.Duplicate);
        return new NewNameCheck(name, NewNameProblem.None);
    }
}
