namespace Sholto.Interface.MainUI.ViewModels.Naming;

/// <summary>Judges a typed crate or tag name against the names already taken.</summary>
public interface INewNameValidator
{
    /// <summary>Longest name accepted.</summary>
    int MaxLength { get; }

    /// <summary>Trims the name and collapses runs of spaces; rejects an empty name, one over <see cref="MaxLength"/>, and one
    /// that equals (ignoring case) a name in <paramref name="existing"/>.</summary>
    NewNameCheck Check(string? raw, IEnumerable<string> existing);
}
