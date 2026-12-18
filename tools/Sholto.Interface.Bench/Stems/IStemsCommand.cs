namespace Sholto.Interface.Bench.Stems;

public interface IStemsCommand
{
    /// <summary>`stems <file> [--shift-offset N] [-d cpu|cuda|auto] [--threads N]`: runs the bundled stem worker on the file in a scratch
    /// folder and prints its per-stage timings (decode, STFT, ORT, iSTFT, write).</summary>
    int Run(string[] args);
}
