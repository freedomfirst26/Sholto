using System.Text.RegularExpressions;
using Sholto.Interface.Faceplate.Devices.DdjFlx4;
using Sholto.Interface.Faceplate.Model;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The bundled tour, read through the loader as the app reads it: its size, its essential path, its
/// controller controls and its copy.</summary>
public class TutorialScriptContentTests
{
    private const int MaxTitle = 32;
    private const int MaxBody = 160;
    private const int MaxSentences = 2;

    private readonly TutorialScript _script;

    public TutorialScriptContentTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _script = new TutorialScriptLoader(new TutorialScriptFactory()).Load();
    }

    private IEnumerable<TutorialStep> Steps => _script.Chapters.SelectMany(c => c.Steps);

    [Fact]
    public void The_bundled_tour_has_11_chapters_and_59_steps()
    {
        Assert.Equal(
            ["screen", "library", "search", "organise", "load", "waveform", "tuner", "stems", "mixing", "settings", "controller"],
            _script.Chapters.Select(c => c.Id));
        Assert.Equal(59, Steps.Count());
    }

    [Fact]
    public void The_essential_chapters_are_screen_library_search_load_waveform_controller()
    {
        Assert.Equal(
            ["screen", "library", "search", "load", "waveform", "controller"],
            _script.Chapters.Where(c => c.IsEssential).Select(c => c.Id));
        Assert.Equal(37, _script.Chapters.Where(c => c.IsEssential).Sum(c => c.Steps.Count));
    }

    [Fact]
    public void The_chapters_needing_a_loaded_deck_are_waveform_tuner_and_stems()
    {
        Assert.Equal(
            ["waveform", "tuner", "stems"],
            _script.Chapters.Where(c => c.Need == TutorialNeed.DeckLoaded).Select(c => c.Id));
    }

    [Fact]
    public void Every_control_is_a_DDJ_FLX4_control()
    {
        var doc = new FaceplateDocLoader().Load(new DdjFlx4Faceplate());
        var known = doc.Controls.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);

        var controls = Steps.Where(s => s.ControlId is not null).Select(s => s.ControlId!).ToList();

        Assert.NotEmpty(controls);
        Assert.All(controls, id => Assert.Contains(id, known));
    }

    [Fact]
    public void Card_copy_fits()
    {
        Assert.All(Steps, step =>
        {
            Assert.True(step.Title.Length <= MaxTitle, $"{step.Id}: title is {step.Title.Length} characters");
            Assert.True(step.Body.Length <= MaxBody, $"{step.Id}: body is {step.Body.Length} characters");
            var sentences = Regex.Matches(step.Body, @"[.!?](\s|$)").Count;
            Assert.True(sentences <= MaxSentences, $"{step.Id}: body has {sentences} sentences");
        });
    }

    [Fact]
    public void Decks_are_minus_one_zero_or_one()
    {
        Assert.All(Steps, step =>
        {
            Assert.InRange(step.TargetDeck, -1, 1);
            Assert.InRange(step.AdvanceDeck, -1, 1);
        });
    }

    [Fact]
    public void Every_chapter_icon_is_a_tour_glyph_key()
    {
        Assert.Equal(
            ["TourScreenGlyph", "TourLibraryGlyph", "TourSearchGlyph", "TourCratesGlyph", "TourLoadGlyph",
             "TourWaveformGlyph", "TourTunerGlyph", "TourStemsGlyph", "TourMixGlyph", "TourSettingsGlyph",
             "TourControllerGlyph"],
            _script.Chapters.Select(c => c.IconKey));
    }
}
