namespace Sholto.Interface.Bench.Beats;

public interface IBeatsCommand
{
    /// <summary>`beats &lt;file&gt; [-o out.beats]`: decodes like the app, runs the built-in beat tracker, and writes
    /// `TIME&lt;TAB&gt;BEAT_NUMBER` lines (1 = downbeat), the same format Beat This! wrote.</summary>
    int Run(string[] args);
}
