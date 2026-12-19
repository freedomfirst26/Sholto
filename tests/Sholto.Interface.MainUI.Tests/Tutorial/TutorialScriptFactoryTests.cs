using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The tour file's parser, on inline JSON: order, defaults, and the mistakes it refuses.</summary>
public class TutorialScriptFactoryTests
{
    private readonly TutorialScriptFactory _factory = new();

    [Fact]
    public void Parses_chapters_and_steps_in_order()
    {
        var script = _factory.Create("""
            { "chapters": [
              { "id": "a", "title": "A", "icon": "TourScreenGlyph", "essential": true, "need": "none",
                "steps": [ { "id": "a.1", "target": "x", "title": "One", "body": "First." },
                           { "id": "a.2", "target": "y", "title": "Two", "body": "Second." } ] },
              { "id": "b", "title": "B", "icon": "TourLoadGlyph", "essential": false, "need": "deckLoaded",
                "steps": [ { "id": "b.1", "target": "deck.bpm", "deck": 1, "side": "right", "title": "Three",
                             "body": "Third.", "keys": ["G", "Shift+1"], "advance": "tunerOpened",
                             "advanceDeck": 1 } ] }
            ] }
            """);

        Assert.Equal(["a", "b"], script.Chapters.Select(c => c.Id));
        Assert.Equal(["a.1", "a.2"], script.Chapters[0].Steps.Select(s => s.Id));
        Assert.True(script.Chapters[0].IsEssential);
        Assert.Equal("TourScreenGlyph", script.Chapters[0].IconKey);
        Assert.Equal(TutorialNeed.DeckLoaded, script.Chapters[1].Need);
        var step = script.Chapters[1].Steps[0];
        Assert.Equal("b", step.ChapterId);
        Assert.Equal("deck.bpm", step.TargetId);
        Assert.Equal(1, step.TargetDeck);
        Assert.Equal(CalloutSide.Right, step.Side);
        Assert.Equal(["G", "Shift+1"], step.Keys);
        Assert.Equal(TutorialAdvance.TunerOpened, step.Advance);
        Assert.Equal(1, step.AdvanceDeck);
        Assert.True(step.IsTry);
    }

    [Fact]
    public void Omitted_fields_take_their_defaults()
    {
        var script = _factory.Create("""
            { "chapters": [ { "id": "a", "title": "A", "icon": "I",
              "steps": [ { "id": "a.1", "target": "x", "title": "T", "body": "B." } ] } ] }
            """);

        var chapter = script.Chapters[0];
        Assert.False(chapter.IsEssential);
        Assert.Equal(TutorialNeed.None, chapter.Need);
        var step = chapter.Steps[0];
        Assert.Equal(-1, step.TargetDeck);
        Assert.Equal(CalloutSide.Auto, step.Side);
        Assert.Empty(step.Keys);
        Assert.Equal(TutorialAdvance.Next, step.Advance);
        Assert.Equal(-1, step.AdvanceDeck);
        Assert.Null(step.ControlId);
        Assert.False(step.IsTry);
    }

    [Fact]
    public void A_missing_target_is_a_centred_step()
    {
        var script = _factory.Create("""
            { "chapters": [ { "id": "a", "title": "A", "icon": "I",
              "steps": [ { "id": "a.1", "title": "T", "body": "B." } ] } ] }
            """);

        Assert.Null(script.Chapters[0].Steps[0].TargetId);
    }

    [Fact]
    public void Rejects_a_duplicate_step_id()
    {
        var ex = Assert.Throws<InvalidDataException>(() => _factory.Create("""
            { "chapters": [
              { "id": "a", "title": "A", "icon": "I", "steps": [ { "id": "same.step", "title": "T", "body": "B." } ] },
              { "id": "b", "title": "B", "icon": "I", "steps": [ { "id": "same.step", "title": "T", "body": "B." } ] }
            ] }
            """));

        Assert.Contains("same.step", ex.Message);
    }

    [Fact]
    public void Rejects_controlPressed_without_a_control()
    {
        var ex = Assert.Throws<InvalidDataException>(() => _factory.Create("""
            { "chapters": [ { "id": "a", "title": "A", "icon": "I",
              "steps": [ { "id": "a.press", "title": "T", "body": "B.", "advance": "controlPressed" } ] } ] }
            """));

        Assert.Contains("a.press", ex.Message);
    }

    [Fact]
    public void Rejects_an_unknown_advance()
    {
        var ex = Assert.Throws<InvalidDataException>(() => _factory.Create("""
            { "chapters": [ { "id": "a", "title": "A", "icon": "I",
              "steps": [ { "id": "a.odd", "title": "T", "body": "B.", "advance": "teleported" } ] } ] }
            """));

        Assert.Contains("a.odd", ex.Message);
    }

    [Fact]
    public void Rejects_an_unknown_side_or_need()
    {
        var side = Assert.Throws<InvalidDataException>(() => _factory.Create("""
            { "chapters": [ { "id": "a", "title": "A", "icon": "I",
              "steps": [ { "id": "a.side", "title": "T", "body": "B.", "side": "underneath" } ] } ] }
            """));
        var need = Assert.Throws<InvalidDataException>(() => _factory.Create("""
            { "chapters": [ { "id": "needy", "title": "A", "icon": "I", "need": "coffee",
              "steps": [ { "id": "a.1", "title": "T", "body": "B." } ] } ] }
            """));

        Assert.Contains("a.side", side.Message);
        Assert.Contains("needy", need.Message);
    }

    [Fact]
    public void Rejects_an_empty_chapter()
    {
        var ex = Assert.Throws<InvalidDataException>(() => _factory.Create("""
            { "chapters": [ { "id": "hollow", "title": "A", "icon": "I", "steps": [] } ] }
            """));

        Assert.Contains("hollow", ex.Message);
    }
}
