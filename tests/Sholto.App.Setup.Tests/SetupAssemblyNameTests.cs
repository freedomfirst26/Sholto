using System.Xml.Linq;
using Sholto.App.ExternalTools;

namespace Sholto.App.Setup.Tests;

/// <summary>The installer's executable name is written in three places that must agree: the exe project, the name the
/// app looks for, and the release (which ships sholto-setup / sholto-setup.exe).</summary>
public sealed class SetupAssemblyNameTests
{
    [Fact]
    public void The_exe_is_named_what_the_app_and_release_call_it()
    {
        var project = XDocument.Load(Path.Combine(RepoRoot(), "src", "Sholto.Setup", "Sholto.Setup.csproj"));
        var assemblyName = project.Descendants("AssemblyName").Single().Value;

        Assert.Equal("sholto-setup", ExternalToolNames.Setup);
        Assert.Equal(ExternalToolNames.Setup, assemblyName);
    }

    [Fact]
    public void The_built_exe_is_beside_the_tests_under_that_name()
    {
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, ExternalToolNames.Setup + ".dll")));
    }

    private string RepoRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Sholto.slnx"))) return folder.FullName;
        }

        throw new DirectoryNotFoundException($"Sholto.slnx not found in or above {AppContext.BaseDirectory}.");
    }
}
