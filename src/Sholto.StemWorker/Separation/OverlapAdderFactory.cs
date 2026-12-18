namespace Sholto.StemWorker.Separation;

public sealed class OverlapAdderFactory(ISegmentPlanner planner) : IOverlapAdderFactory
{
    private readonly ISegmentPlanner _planner = planner;

    public IOverlapAdder Create(SeparationPlan plan) => new OverlapAdder(plan, _planner.Weights);
}
