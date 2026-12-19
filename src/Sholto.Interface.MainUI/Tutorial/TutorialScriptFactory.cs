using System.Text.Json;
using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds a <see cref="TutorialScript"/> from the text of a tour file (<c>Tutorial/tutorial.json</c>).
/// <para>Shape: <c>{ "chapters": [ { id, title, icon, essential, need, steps: [ { id, target, deck, side, title,
/// body, keys, advance, advanceDeck, control } ] } ] }</c>. Enum values are camelCase. An omitted field takes its
/// default: <c>deck</c> -1, <c>side</c> auto, <c>keys</c> empty, <c>advance</c> next, <c>advanceDeck</c> -1,
/// <c>target</c> and <c>control</c> null (a null target is a centred card), <c>essential</c> false,
/// <c>need</c> none.</para>
/// <para>Throws <see cref="InvalidDataException"/> naming the offending id for a step id used twice, a chapter
/// with no steps, <c>controlPressed</c> without a <c>control</c>, an unknown <c>advance</c>, <c>side</c> or
/// <c>need</c>, or a missing id, title or body.</para></summary>
public sealed class TutorialScriptFactory : ITutorialScriptFactory
{
    private const int AnyDeck = -1;

    public TutorialScript Create(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("chapters", out var chaptersElement)
            || chaptersElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("tour file has no \"chapters\" array");

        var stepIds = new HashSet<string>(StringComparer.Ordinal);
        var chapterIds = new HashSet<string>(StringComparer.Ordinal);
        var chapters = new List<TutorialChapter>();
        foreach (var chapterElement in chaptersElement.EnumerateArray())
        {
            var chapter = ReadChapter(chapterElement, stepIds);
            if (!chapterIds.Add(chapter.Id))
                throw new InvalidDataException($"chapter id '{chapter.Id}' is used twice");
            chapters.Add(chapter);
        }
        return new TutorialScript(chapters);
    }

    private TutorialChapter ReadChapter(JsonElement element, HashSet<string> stepIds)
    {
        var id = RequiredString(element, "id", "a chapter");
        var title = RequiredString(element, "title", $"chapter '{id}'");
        var icon = RequiredString(element, "icon", $"chapter '{id}'");
        var essential = element.TryGetProperty("essential", out var e) && e.ValueKind == JsonValueKind.True;
        var need = ReadEnum(element, "need", TutorialNeed.None, $"chapter '{id}'");

        var steps = new List<TutorialStep>();
        if (element.TryGetProperty("steps", out var stepsElement) && stepsElement.ValueKind == JsonValueKind.Array)
            foreach (var stepElement in stepsElement.EnumerateArray())
            {
                var step = ReadStep(stepElement, id);
                if (!stepIds.Add(step.Id))
                    throw new InvalidDataException($"step id '{step.Id}' is used twice");
                steps.Add(step);
            }
        if (steps.Count == 0)
            throw new InvalidDataException($"chapter '{id}' has no steps");

        return new TutorialChapter(id, title, icon, essential, need, steps);
    }

    private TutorialStep ReadStep(JsonElement element, string chapterId)
    {
        var id = RequiredString(element, "id", $"a step in chapter '{chapterId}'");
        var owner = $"step '{id}'";
        var advance = ReadEnum(element, "advance", TutorialAdvance.Next, owner);
        var control = OptionalString(element, "control");
        if (advance == TutorialAdvance.ControlPressed && control is null)
            throw new InvalidDataException($"{owner} waits for controlPressed but names no control");

        return new TutorialStep(
            Id: id,
            ChapterId: chapterId,
            TargetId: OptionalString(element, "target"),
            TargetDeck: OptionalInt(element, "deck", AnyDeck, owner),
            Side: ReadEnum(element, "side", CalloutSide.Auto, owner),
            Title: RequiredString(element, "title", owner),
            Body: RequiredString(element, "body", owner),
            Keys: ReadKeys(element, owner),
            Advance: advance,
            AdvanceDeck: OptionalInt(element, "advanceDeck", AnyDeck, owner),
            ControlId: control);
    }

    private string RequiredString(JsonElement element, string name, string owner)
    {
        var value = OptionalString(element, name);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException($"{owner} has no \"{name}\"");
        return value;
    }

    private string? OptionalString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private int OptionalInt(JsonElement element, string name, int fallback, string owner)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return fallback;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
            throw new InvalidDataException($"{owner} has a \"{name}\" that is not a whole number");
        return number;
    }

    private IReadOnlyList<string> ReadKeys(JsonElement element, string owner)
    {
        if (!element.TryGetProperty("keys", out var keys) || keys.ValueKind == JsonValueKind.Null) return [];
        if (keys.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"{owner} has \"keys\" that is not a list");
        return keys.EnumerateArray()
            .Select(k => k.ValueKind == JsonValueKind.String
                ? k.GetString()!
                : throw new InvalidDataException($"{owner} has a key that is not text"))
            .ToList();
    }

    /// <summary>Reads a camelCase enum value; absent or null takes <paramref name="fallback"/>.</summary>
    private T ReadEnum<T>(JsonElement element, string name, T fallback, string owner) where T : struct, Enum
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return fallback;
        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        foreach (var candidate in Enum.GetValues<T>())
            if (JsonNamingPolicy.CamelCase.ConvertName(candidate.ToString()) == text)
                return candidate;
        throw new InvalidDataException($"{owner} has an unknown \"{name}\" value '{value}'");
    }
}
