using System.Xml.Linq;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>Keeps the bundled tour honest: every target a step points at is marked with <c>GuideTarget.Id</c> in some
/// main-window view.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TutorialTargetsTests
{
    private const string GuideNamespace = "using:Sholto.Interface.MainUI.Controls.Guide";

    [Fact]
    public void Every_tour_target_is_set_in_a_view()
    {
        AvaloniaTestApp.EnsureStarted();
        var script = new TutorialScriptLoader(new TutorialScriptFactory()).Load();
        var views = Path.Combine(RepoRoot(), "src", "Sholto.Interface.MainUI", "Views");
        var marked = Directory.EnumerateFiles(views, "*.axaml")
            .SelectMany(TargetIds)
            .ToHashSet(StringComparer.Ordinal);

        var missing = script.Chapters
            .SelectMany(chapter => chapter.Steps)
            .Where(step => step.TargetId is not null && !marked.Contains(step.TargetId))
            .Select(step => $"{step.Id} → {step.TargetId}")
            .ToList();

        Assert.Empty(missing);
    }

    private IEnumerable<string> TargetIds(string path) =>
        XDocument.Load(path).Descendants()
            .SelectMany(element => element.Attributes())
            .Where(attribute => attribute.Name.NamespaceName == GuideNamespace && attribute.Name.LocalName == "GuideTarget.Id")
            .Select(attribute => attribute.Value);

    private string RepoRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Sholto.slnx")))
                return folder.FullName;
        }
        throw new DirectoryNotFoundException($"Sholto.slnx not found in or above {AppContext.BaseDirectory}.");
    }
}
