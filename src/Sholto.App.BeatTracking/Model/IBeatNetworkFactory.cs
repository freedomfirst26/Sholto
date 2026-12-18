namespace Sholto.App.BeatTracking.Model;

public interface IBeatNetworkFactory
{
    IBeatNetwork Create(BeatModelWeights weights);
}
