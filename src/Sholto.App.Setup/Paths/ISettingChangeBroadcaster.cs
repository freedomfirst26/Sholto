namespace Sholto.App.Setup.Paths;

/// <summary>Tells running programs (Explorer, new terminals) that the user's environment variables changed.</summary>
public interface ISettingChangeBroadcaster
{
    /// <summary>Broadcasts the change. Never throws; a failure only means running programs see it later.</summary>
    void EnvironmentChanged();
}
