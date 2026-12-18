namespace Sholto.App.ExternalTools;

/// <summary>Stops and resumes a process and everything it started.</summary>
public interface IProcessTreeSignaller
{
    /// <summary>Freezes the process and all its descendants (SIGSTOP).</summary>
    void Stop(int rootPid);

    /// <summary>Resumes them (SIGCONT).</summary>
    void Continue(int rootPid);
}
