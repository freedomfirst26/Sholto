using Sholto.App.Analysis.Scheduling;

namespace Sholto.Host;

/// <summary>Builds the background-work options.</summary>
public interface IBackgroundWorkOptionsFactory
{
    BackgroundWorkOptions Create();
}
