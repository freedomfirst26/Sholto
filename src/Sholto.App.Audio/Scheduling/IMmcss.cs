namespace Sholto.App.Audio.Scheduling;

/// <summary>The Windows Multimedia Class Scheduler Service. It can only promote the thread that calls it.</summary>
public interface IMmcss
{
    /// <summary>Joins the calling thread to the named MMCSS task (e.g. "Pro Audio"). Never throws.</summary>
    MmcssJoin Join(string taskName);
}
