using Sholto.Data;

namespace Sholto.App.Lifecycle;

/// <summary>Turns the tour's saved progress to the settings text <c>Status|stepId|chapter,chapter</c> and back.</summary>
public interface ITutorialProgressCodec
{
    /// <summary>The settings text for <paramref name="progress"/>; a null step and no chapters are empty fields.</summary>
    string Encode(TutorialProgress progress);

    /// <summary>The progress in <paramref name="stored"/>. Absent or unreadable text (not three fields, or an unknown
    /// status) reads as not started; a known status keeps whatever step and chapters it names.</summary>
    TutorialProgress Decode(string? stored);
}
