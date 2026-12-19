using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.AppMenu;

/// <summary>Builds the text of the Linux app-menu entry (a freedesktop <c>.desktop</c> file).</summary>
public interface IDesktopEntryFactory
{
    /// <summary>The entry for the app in <paramref name="layout"/>; an <c>Icon=</c> line only when
    /// <paramref name="hasIcon"/>.</summary>
    string Create(InstallLayout layout, bool hasIcon);

    /// <summary>Where the entry's icon is in <paramref name="layout"/> (it may not exist).</summary>
    string IconPath(InstallLayout layout);
}
