namespace Sholto.App.Audio.Dropouts;

/// <summary>Finds a process's playback stream in a <c>pw-dump</c> listing.</summary>
public interface IOwnStreamFactory
{
    /// <summary>The playback stream (media class Stream/Output/Audio) the process opened, the newest if there are several; null if none.</summary>
    OwnStream? Create(string pwDumpJson, int processId);
}
