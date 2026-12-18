namespace Sholto.App.Analysis.Scheduling;

/// <summary>How hard background analysis works and how politely, supplied via <c>IOptions&lt;BackgroundWorkOptions&gt;</c>.
/// Analysis (Beat This!, stem worker, ffmpeg children and the in-process peaks, key and decode work) must never
/// compete with the audio callback for the CPU, so it runs at the lowest priority there is.</summary>
public sealed class BackgroundWorkOptions
{
    /// <summary>Master switch. When false nothing is deprioritised, paused or confined (the A/B baseline).
    /// The Host sets it from <c>SHOLTO_BACKGROUND_PRIORITY=0</c>.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Dedicated idle-priority threads that run the in-process analysis work (peaks, key estimate, decode).</summary>
    public int Threads { get; set; } = 3;

    /// <summary>Cap for the numeric libraries inside each analysis child (<c>OMP_NUM_THREADS</c>), i.e. the stem worker process.</summary>
    public int ThreadsPerTool { get; set; } = 4;

    /// <summary>While any deck plays, a whole-library analysis starts no new track and its running tool processes
    /// are stopped (SIGSTOP), then resumed when every deck has stopped. The track just loaded onto a deck is not paused.</summary>
    public bool PauseBatchWhilePlaying { get; set; } = true;

    /// <summary>Run each analysis child in its own systemd user scope with a minimal CPU and IO weight, when systemd allows it.</summary>
    public bool UseSystemdScope { get; set; } = true;

    /// <summary>The scope's <c>CPUWeight</c> (1 to 10000; the default share is 100).</summary>
    public int CpuWeight { get; set; } = 1;

    /// <summary>The scope's <c>IOWeight</c> (1 to 10000; the default share is 100).</summary>
    public int IoWeight { get; set; } = 1;
}
