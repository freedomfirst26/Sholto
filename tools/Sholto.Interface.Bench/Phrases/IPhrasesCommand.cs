namespace Sholto.Interface.Bench.Phrases;

public interface IPhrasesCommand
{
    /// <summary>`phrases [--crate NAME] [--db PATH]`: measures the phrase-section analyser against the Memory markers you placed
    /// in a crate (default `phrase-truth`, default library `~/.local/share/sholto/library.db`, opened read-only), printing a row per
    /// label, the detections with no label, and the summary metrics.</summary>
    int Run(string[] args);
}
