namespace Sholto.App.ExternalTools;

/// <summary>Freezes whole-library analysis tool processes while a deck plays. Only processes started inside a batch run
/// are tracked; the track just loaded onto a deck is never frozen.</summary>
public interface IBatchProcessPauser
{
    /// <summary>Starts tracking a just-started tool process (frozen at once if a deck is already playing). Dispose when it ends.
    /// Does nothing, and returns a harmless disposable, when the caller is not inside a batch run.</summary>
    IDisposable Track(int pid);
}
