using Avalonia.Platform;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Reads the bundled tour, <c>Tutorial/tutorial.json</c> (an <c>AvaloniaResource</c>), through
/// Avalonia's <c>AssetLoader</c>, as the theme loader reads bundled themes, and hands the text to the factory.
/// Needs a live (even if unstarted) Avalonia application.</summary>
public sealed class TutorialScriptLoader(ITutorialScriptFactory factory) : ITutorialScriptLoader
{
    private const string ScriptUri = "avares://Sholto.Interface.MainUI/Tutorial/tutorial.json";

    private readonly ITutorialScriptFactory _factory = factory;

    public TutorialScript Load()
    {
        using var stream = AssetLoader.Open(new Uri(ScriptUri));
        using var reader = new StreamReader(stream);
        return _factory.Create(reader.ReadToEnd());
    }
}
