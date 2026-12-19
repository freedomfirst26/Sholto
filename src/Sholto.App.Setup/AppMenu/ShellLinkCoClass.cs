using System.Runtime.InteropServices;

namespace Sholto.App.Setup.AppMenu;

/// <summary>The shell's <c>ShellLink</c> coclass (CLSID_ShellLink). <c>new ShellLinkCoClass()</c> creates the COM object;
/// cast it to <see cref="IShellLinkW"/> to set the link and to <see cref="System.Runtime.InteropServices.ComTypes.IPersistFile"/>
/// to save or load it. Built-in COM, so <c>sholto-setup</c> is never trimmed.</summary>
[ComImport]
[Guid("00021401-0000-0000-C000-000000000046")]
internal class ShellLinkCoClass
{
}
