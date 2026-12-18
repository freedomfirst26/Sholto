namespace Sholto.StemWorker.Cli;

public interface ICliArgumentsFactory
{
    /// <summary>Reads <c>[-d cuda|cpu|auto] --out DIR --filename {stem}.{ext} INPUT</c> and the worker's own switches.</summary>
    CliArguments Create(string[] args);
}
