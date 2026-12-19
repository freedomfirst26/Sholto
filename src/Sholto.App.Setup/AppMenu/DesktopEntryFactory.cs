using System.Text;
using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.AppMenu;

/// <summary>
/// The <c>.desktop</c> entry get-sholto.sh wrote: name, comment, Exec, Path, Icon (when shipped), Terminal, Categories.
/// <c>Exec</c> follows the Desktop Entry spec: a path with a space or a reserved character is double-quoted, with
/// <c>"</c>, <c>`</c>, <c>$</c> and <c>\</c> escaped inside the quotes, and every backslash then doubled as the spec's
/// string escaping requires.
/// </summary>
public sealed class DesktopEntryFactory(SetupOptions options) : IDesktopEntryFactory
{
    private const string ReservedInExec = " \t\n\"'\\><~|&;$*?#()`";
    private const string EscapedInQuotes = "\"`$\\";

    private readonly SetupOptions _options = options;

    public string Create(InstallLayout layout, bool hasIcon)
    {
        var text = new StringBuilder();
        text.Append("[Desktop Entry]\n");
        text.Append("Type=Application\n");
        text.Append($"Name={_options.MenuName}\n");
        text.Append($"Comment={_options.MenuComment}\n");
        text.Append($"Exec={ExecArgument(layout.AppExecutable)}\n");
        text.Append($"Path={layout.AppDir}\n");
        if (hasIcon) text.Append($"Icon={IconPath(layout)}\n");
        text.Append("Terminal=false\n");
        text.Append($"Categories={_options.DesktopCategories}\n");
        return text.ToString();
    }

    public string IconPath(InstallLayout layout) => Path.Combine(layout.AppDir, _options.IconFileName);

    private string ExecArgument(string path)
    {
        if (path.IndexOfAny(ReservedInExec.ToCharArray()) < 0) return path;
        var quoted = new StringBuilder("\"");
        foreach (var c in path)
        {
            if (EscapedInQuotes.Contains(c)) quoted.Append('\\');
            quoted.Append(c);
        }
        quoted.Append('"');
        return quoted.ToString().Replace("\\", "\\\\", StringComparison.Ordinal);
    }
}
