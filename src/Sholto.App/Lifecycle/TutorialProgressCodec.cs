using Sholto.Data;

namespace Sholto.App.Lifecycle;

/// <inheritdoc cref="ITutorialProgressCodec"/>
public sealed class TutorialProgressCodec : ITutorialProgressCodec
{
    private const char FieldSeparator = '|';
    private const char ChapterSeparator = ',';

    public string Encode(TutorialProgress progress) =>
        string.Join(FieldSeparator, progress.Status.ToString(), progress.StepId ?? string.Empty,
            string.Join(ChapterSeparator, progress.DoneChapters ?? []));

    public TutorialProgress Decode(string? stored)
    {
        if (string.IsNullOrEmpty(stored)) return NotStarted();
        var fields = stored.Split(FieldSeparator);
        if (fields.Length != 3) return NotStarted();
        if (!Enum.TryParse<TutorialStatus>(fields[0], ignoreCase: false, out var status)
            || !fields[0].All(char.IsLetter)) return NotStarted();
        var step = fields[1].Length == 0 ? null : fields[1];
        var chapters = fields[2].Split(ChapterSeparator, StringSplitOptions.RemoveEmptyEntries);
        return new TutorialProgress(status, step, chapters);
    }

    private TutorialProgress NotStarted() => new(TutorialStatus.NotStarted, null, []);
}
