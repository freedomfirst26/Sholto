namespace Sholto.StemWorker.Separation;

public interface IOverlapAdderFactory
{
    IOverlapAdder Create(SeparationPlan plan);
}
