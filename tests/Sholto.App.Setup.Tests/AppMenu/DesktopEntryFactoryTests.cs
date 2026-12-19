using Sholto.App.Setup.AppMenu;
using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.Tests.AppMenu;

public sealed class DesktopEntryFactoryTests
{
    private readonly DesktopEntryFactory _factory = new(new SetupOptions());

    [Fact]
    public void It_writes_the_lines_get_sholto_wrote()
    {
        Assert.Equal(
            "[Desktop Entry]\n" +
            "Type=Application\n" +
            "Name=Sholto\n" +
            "Comment=DJ software for the Pioneer DDJ-FLX4\n" +
            "Exec=/home/a/sholto/Sholto\n" +
            "Path=/home/a/sholto\n" +
            "Icon=/home/a/sholto/sholto.png\n" +
            "Terminal=false\n" +
            "Categories=AudioVideo;Audio;Music;\n",
            _factory.Create(Layout("/home/a/sholto"), hasIcon: true));
    }

    [Fact]
    public void Icon_is_written_only_with_an_icon() =>
        Assert.DoesNotContain("Icon=", _factory.Create(Layout("/home/a/sholto"), hasIcon: false));

    [Fact]
    public void A_path_with_a_space_is_quoted_in_Exec()
    {
        var entry = _factory.Create(Layout("/home/a b/sholto"), hasIcon: false);

        Assert.Contains("Exec=\"/home/a b/sholto/Sholto\"\n", entry);
        Assert.Contains("Path=/home/a b/sholto\n", entry);
    }

    [Fact]
    public void A_dollar_in_a_quoted_Exec_is_escaped() =>
        Assert.Contains("Exec=\"/home/a $b/Sholto\"".Replace("$", "\\\\$"), _factory.Create(Layout("/home/a $b"), hasIcon: false));

    [Fact]
    public void The_icon_sits_in_the_app_folder() =>
        Assert.Equal("/home/a/sholto/sholto.png", _factory.IconPath(Layout("/home/a/sholto")));

    private static InstallLayout Layout(string root) =>
        new(root, root, root + "/.version", root + "/Sholto", root + "/sholto-setup", ReplaceWholeAppDir: false);
}
