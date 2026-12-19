using System.Xml.Linq;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>Pins the <c>GuideTarget.Id</c> marks the tour points at in the deck, search and Track List views: each view
/// carries exactly the ids the tour script names for it.</summary>
public class ViewTargetsTests
{
    private const string GuideNamespace = "using:Sholto.Interface.MainUI.Controls.Guide";

    [Theory]
    [InlineData("DeckView.axaml", new[]
    {
        "deck", "deck.title", "deck.key", "deck.disc", "deck.bpm", "deck.stems", "deck.stemStatus",
        "deck.effects", "deck.waveform", "deck.minimap", "deck.tuner",
    })]
    [InlineData("SearchOverlay.axaml", new[] { "search.query", "search.results", "search.slots", "search.rail" })]
    [InlineData("TrackListHeader.axaml", new[] { "library.saveAsCrate" })]
    [InlineData("TrackListEmpty.axaml", new[] { "library.list" })]
    public void Each_view_carries_its_guide_targets(string view, string[] expected)
    {
        var ids = TargetIds(Path.Combine(RepoRoot(), "src", "Sholto.Interface.MainUI", "Views", view));

        Assert.Equal(expected.Order(StringComparer.Ordinal), ids.Order(StringComparer.Ordinal));
    }

    private IReadOnlyList<string> TargetIds(string path) =>
        XDocument.Load(path).Descendants()
            .SelectMany(element => element.Attributes())
            .Where(attribute => attribute.Name.NamespaceName == GuideNamespace && attribute.Name.LocalName == "GuideTarget.Id")
            .Select(attribute => attribute.Value)
            .ToList();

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
