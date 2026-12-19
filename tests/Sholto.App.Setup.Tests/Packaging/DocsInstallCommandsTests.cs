using System.Text.RegularExpressions;

namespace Sholto.App.Setup.Tests.Packaging;

/// <summary>The docs, the site and the app's own messages point at <c>sholto-setup</c>: no page names a deleted
/// installer script, the install doc carries the Windows one-liner, and the Linux one-liner reads the same in every place
/// it is printed as in <c>get-sholto.sh</c> itself. <c>CHANGELOG.md</c> (released history) and <c>docs/plans/**</c> are
/// not scanned.</summary>
public sealed class DocsInstallCommandsTests
{
    private readonly string[] _deletedScriptNames = ["install-deps", "sholto-deps", ".ps1"];

    private readonly string[] _docs =
        ["README.md", "docs/install.md", "docs/features.md", "site/index.html", "THIRD-PARTY-NOTICES.md", "CLAUDE.md"];

    private readonly Regex _linuxOneLiner = new(@"curl -fsSL \S+/get-sholto\.sh \| bash");

    [Fact]
    public void No_doc_names_a_deleted_script()
    {
        var root = RepoRoot();
        foreach (var file in _docs.Select(doc => Path.Combine(root, doc)).Concat(SourceFiles(root)))
        {
            var text = File.ReadAllText(file);
            foreach (var name in _deletedScriptNames)
            {
                Assert.False(text.Contains(name, StringComparison.Ordinal),
                    $"{Path.GetRelativePath(root, file)} still names {name}");
            }
        }
    }

    [Fact]
    public void Install_doc_shows_the_windows_one_liner()
    {
        var install = File.ReadAllText(Path.Combine(RepoRoot(), "docs", "install.md"));

        Assert.Contains("releases/latest/download/sholto-setup-windows-x64.exe", install);
        Assert.Contains("sholto-setup.exe install", install);
    }

    [Fact]
    public void The_linux_one_liner_is_the_same_everywhere()
    {
        var root = RepoRoot();
        var usage = _linuxOneLiner.Match(File.ReadAllText(Path.Combine(root, "get-sholto.sh")));
        Assert.True(usage.Success, "get-sholto.sh has no curl … | bash usage line");

        foreach (var doc in new[] { "README.md", "docs/install.md", "site/index.html" })
        {
            var lines = _linuxOneLiner.Matches(File.ReadAllText(Path.Combine(root, doc)));
            Assert.True(lines.Count > 0, $"{doc} does not show the Linux one-liner");
            Assert.All(lines, line => Assert.Equal(usage.Value, line.Value));
        }
    }

    /// <summary>Every C# source file under <c>src/</c>, except the installer itself (<c>Sholto.App.Setup</c>), which
    /// names the retired scripts on purpose: it deletes them from old installs, and its comments say which script
    /// line each step replaces.</summary>
    private IEnumerable<string> SourceFiles(string root)
    {
        var installer = Path.Combine(root, "src", "Sholto.App.Setup") + Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(installer, StringComparison.Ordinal))
            .Where(file => !IsBuildOutput(root, file));
    }

    private bool IsBuildOutput(string root, string file)
    {
        var parts = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar);
        return parts.Contains("bin") || parts.Contains("obj");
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
