using System.Diagnostics;

namespace Sholto.App.ExternalTools.Confinement;

/// <summary>The Windows job-object calls <see cref="JobObjectProcessGroup"/> needs, behind an interface so its logic
/// is tested on Linux. No member throws: a native failure returns false (or 0 from <see cref="Create"/>).</summary>
public interface IJobObjectApi
{
    /// <summary>Creates an unnamed job object; 0 on failure.</summary>
    nint Create();

    /// <summary>Every process in the job runs at <c>IDLE_PRIORITY_CLASS</c>, and closing the job's last handle kills
    /// them all (<c>JOB_OBJECT_LIMIT_PRIORITY_CLASS | JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE</c>).</summary>
    bool LimitToIdlePriority(nint job);

    /// <summary>Weight-based CPU rate control (<c>ENABLE | WEIGHT_BASED</c>), <paramref name="weight"/> 1 to 9.</summary>
    bool SetCpuWeight(nint job, int weight);

    /// <summary>Hard-capped CPU rate control (<c>ENABLE | HARD_CAP</c>), <paramref name="rate"/> in cycles per 10,000.</summary>
    bool SetCpuHardCap(nint job, int rate);

    /// <summary>Puts <paramref name="process"/> (and so every child it starts from now on) in the job. False when the
    /// process has already exited or access is denied.</summary>
    bool Assign(nint job, Process process);

    /// <summary>Closes the job handle.</summary>
    void Close(nint job);

    /// <summary>The Win32 error of the last call that failed (-1 when the call could not be made at all).</summary>
    int LastError();
}
