namespace Sholto.StemWorker.Cli;

public interface IStemWorkerCli
{
    Task<int> RunAsync(string[] args, CancellationToken ct);
}
