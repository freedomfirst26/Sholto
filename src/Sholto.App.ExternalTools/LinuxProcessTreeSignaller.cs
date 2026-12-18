using System.Runtime.InteropServices;

namespace Sholto.App.ExternalTools;

/// <summary>Signals a process tree found by walking <c>/proc/&lt;pid&gt;/stat</c> parent links. The tool wrappers (launcher
/// scripts and worker processes) are real children, so the whole tree is signalled, root first on stop and last on resume.</summary>
public sealed class LinuxProcessTreeSignaller : IProcessTreeSignaller
{
    private const int SigStop = 19;
    private const int SigCont = 18;

    public void Stop(int rootPid) => Signal(rootPid, SigStop, rootFirst: true);

    public void Continue(int rootPid) => Signal(rootPid, SigCont, rootFirst: false);

    private void Signal(int rootPid, int signal, bool rootFirst)
    {
        var tree = Tree(rootPid);
        if (!rootFirst) tree.Reverse();
        foreach (var pid in tree) Native.kill(pid, signal);
    }

    /// <summary>The root and every descendant, parents before children.</summary>
    private List<int> Tree(int rootPid)
    {
        var childrenOf = new Dictionary<int, List<int>>();
        foreach (var dir in Directory.EnumerateDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(dir), out var pid)) continue;
            try
            {
                var stat = File.ReadAllText(Path.Combine(dir, "stat"));
                // "pid (comm) S ppid ..." — comm may contain spaces and parentheses, so read after the last ')'.
                var rest = stat[(stat.LastIndexOf(')') + 2)..].Split(' ');
                var ppid = int.Parse(rest[1]);
                if (!childrenOf.TryGetValue(ppid, out var list)) childrenOf[ppid] = list = [];
                list.Add(pid);
            }
            catch (Exception)
            {
                // The process exited while we were reading it.
            }
        }

        var result = new List<int> { rootPid };
        for (var i = 0; i < result.Count; i++)
            if (childrenOf.TryGetValue(result[i], out var kids)) result.AddRange(kids);
        return result;
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [DllImport("libc", EntryPoint = "kill")]
        public static extern int kill(int pid, int signal);
    }
}
