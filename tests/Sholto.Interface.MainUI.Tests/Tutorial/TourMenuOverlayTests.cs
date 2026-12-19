using Avalonia;
using Avalonia.Controls;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The tour menu's body in a real ModalShell over the bundled script: one status glyph per row in the shape
/// of its state, the highlighted row, and a click that plays the row's chapter.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TourMenuOverlayTests
{
    private sealed class Rig
    {
        public Rig()
        {
            AvaloniaTestApp.EnsureStarted();
            var script = new TutorialScriptLoader(new TutorialScriptFactory()).Load();
            Script = script;
            Runner = new FakeTourRunner(script, new TutorialProgress(TutorialStatus.InProgress,
                script.Chapters[2].Steps[1].Id, [script.Chapters[0].Id, script.Chapters[1].Id]));
            Menu = new TourMenuViewModel(Runner);
            Menu.Open(TourMenuMood.Menu);
            Overlay = new TourMenuOverlay();
            Screen = new TourTestWindow(1000, 760, new ModalShell { Modal = Menu, Body = Overlay });
        }

        public TutorialScript Script { get; }

        public FakeTourRunner Runner { get; }

        public TourMenuViewModel Menu { get; }

        public TourMenuOverlay Overlay { get; }

        public TourTestWindow Screen { get; }

        public List<T> All<T>(string name) where T : Control =>
            Overlay.GetVisualDescendants().OfType<T>().Where(c => c.Name == name).ToList();

        public List<Border> Rows => Overlay.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("tourRow")).ToList();
    }

    [Fact]
    public void TourMenuOverlay_shows_one_status_glyph_per_row()
    {
        var rig = new Rig();
        var glyphs = rig.All<Path>("StatusGlyph");

        Assert.Equal(rig.Script.Chapters.Count, glyphs.Count);
        Assert.Same(Resource("TourDoneGlyph"), glyphs[0].Data);
        Assert.Same(Resource("TourDoneGlyph"), glyphs[1].Data);
        Assert.Same(Resource("TourCurrentGlyph"), glyphs[2].Data);
        Assert.All(glyphs.Skip(3), g => Assert.Same(Resource("TourNotStartedGlyph"), g.Data));
        Assert.All(glyphs, g => Assert.NotNull(g.Fill));
        rig.Screen.Save("menu.png");
        rig.Screen.Close();
    }

    [Fact]
    public void Essential_rows_show_the_essential_dot_and_every_row_its_icon()
    {
        var rig = new Rig();
        var dots = rig.All<Path>("EssentialGlyph");
        var icons = rig.All<Path>("ChapterGlyph");

        Assert.Equal(rig.Script.Chapters.Select(c => c.IsEssential), dots.Select(d => d.IsVisible));
        Assert.Equal(rig.Script.Chapters.Select(c => Resource(c.IconKey)), icons.Select(i => (object?)i.Data));
        rig.Screen.Close();
    }

    [Fact]
    public void The_arrows_highlight_a_row()
    {
        var rig = new Rig();
        rig.Menu.HandleKey(Key.Down, KeyModifiers.None);
        rig.Menu.HandleKey(Key.Down, KeyModifiers.None);
        rig.Screen.Settle();

        var highlighted = rig.Rows.Select(r => r.Parent is Control p && p.Classes.Contains("highlighted")).ToList();
        Assert.Equal(1, highlighted.IndexOf(true));
        Assert.Single(highlighted, true);
        rig.Screen.Close();
    }

    [Fact]
    public void Clicking_a_row_plays_it()
    {
        var rig = new Rig();
        var row = rig.Rows[3];
        var centre = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), rig.Screen.Window)!.Value;

        rig.Screen.Window.MouseDown(centre, MouseButton.Left);
        rig.Screen.Window.MouseUp(centre, MouseButton.Left);
        rig.Screen.Settle();

        Assert.Equal([rig.Script.Chapters[3].Id], rig.Runner.ChapterStarts);
        Assert.False(rig.Menu.IsOpen);
        rig.Screen.Close();
    }

    private object? Resource(string key) =>
        Application.Current!.TryFindResource(key, out var value) ? value : null;
}
