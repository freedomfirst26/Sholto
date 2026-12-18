namespace Sholto.StemWorker.Separation;

public interface ISeparationProgress
{
    void Report(int segmentsDone, int segmentsTotal);
}
