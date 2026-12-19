using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class InstallLayoutFactoryTests
{
    private static readonly string Home = Path.Combine(Path.GetTempPath(), "home-a");
    private static readonly string LocalAppData = Path.Combine(Path.GetTempPath(), "local-a");

    private static InstallLayoutFactory Factory(bool windows) => new(new SetupOptions(), windows, Home, LocalAppData);

    [Fact]
    public void Linux_installs_into_sholto_under_home_and_unpacks_over()
    {
        var root = Path.Combine(Home, "sholto");

        var layout = Factory(windows: false).Create(null);

        Assert.Equal(new InstallLayout(root, root, Path.Combine(root, ".version"), Path.Combine(root, "Sholto"),
            Path.Combine(root, "sholto-setup"), ReplaceWholeAppDir: false), layout);
    }

    [Fact]
    public void Linux_honours_a_given_folder()
    {
        var root = Path.Combine(Path.GetTempPath(), "elsewhere");

        var layout = Factory(windows: false).Create(root);

        Assert.Equal(new InstallLayout(root, root, Path.Combine(root, ".version"), Path.Combine(root, "Sholto"),
            Path.Combine(root, "sholto-setup"), ReplaceWholeAppDir: false), layout);
    }

    [Fact]
    public void Windows_installs_into_an_app_folder_under_local_app_data_and_replaces_it_whole()
    {
        var root = Path.Combine(LocalAppData, "Sholto");
        var app = Path.Combine(root, "app");

        var layout = Factory(windows: true).Create(null);

        Assert.Equal(new InstallLayout(root, app, Path.Combine(root, ".version"), Path.Combine(app, "Sholto.exe"),
            Path.Combine(app, "sholto-setup.exe"), ReplaceWholeAppDir: true), layout);
    }

    [Fact]
    public void Windows_honours_a_given_folder()
    {
        var root = Path.Combine(Path.GetTempPath(), "elsewhere");
        var app = Path.Combine(root, "app");

        var layout = Factory(windows: true).Create(root);

        Assert.Equal(new InstallLayout(root, app, Path.Combine(root, ".version"), Path.Combine(app, "Sholto.exe"),
            Path.Combine(app, "sholto-setup.exe"), ReplaceWholeAppDir: true), layout);
    }
}
