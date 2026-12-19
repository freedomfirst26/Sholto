namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>Builds a <see cref="TutorialScript"/> from the text of a tour file.</summary>
public interface ITutorialScriptFactory
{
    TutorialScript Create(string json);
}
