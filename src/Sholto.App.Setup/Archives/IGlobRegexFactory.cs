using System.Text.RegularExpressions;

namespace Sholto.App.Setup.Archives;

/// <summary>Turns a path glob (as the GPU pack pins write them) into a regular expression over archive entry paths.</summary>
public interface IGlobRegexFactory
{
    /// <summary>An anchored regex for <paramref name="glob"/>: <c>**/</c> is any number of folders (none included),
    /// <c>*</c> any run of characters within one folder, <c>?</c> one such character; everything else is literal.
    /// Paths use <c>/</c>.</summary>
    Regex Create(string glob);
}
