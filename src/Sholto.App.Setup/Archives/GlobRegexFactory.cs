using System.Text;
using System.Text.RegularExpressions;

namespace Sholto.App.Setup.Archives;

/// <summary>The real <see cref="IGlobRegexFactory"/>. <c>**</c> reaches any depth so that a wheel whose libraries
/// nest deeper than expected (e.g. <c>nvidia/cu13/bin/x86_64/*.dll</c>) still matches.</summary>
public sealed class GlobRegexFactory : IGlobRegexFactory
{
    private const string AnyFolders = "(?:[^/]+/)*";

    public Regex Create(string glob)
    {
        var pattern = new StringBuilder("^");
        for (var i = 0; i < glob.Length; i++)
        {
            var c = glob[i];
            if (c == '*' && i + 1 < glob.Length && glob[i + 1] == '*')
            {
                var endsFolder = i + 2 < glob.Length && glob[i + 2] == '/';
                pattern.Append(endsFolder ? AnyFolders : ".*");
                i += endsFolder ? 2 : 1;
            }
            else if (c == '*') pattern.Append("[^/]*");
            else if (c == '?') pattern.Append("[^/]");
            else pattern.Append(Regex.Escape(c.ToString()));
        }
        pattern.Append('$');
        return new Regex(pattern.ToString(), RegexOptions.CultureInvariant);
    }
}
