using Sholto.App.Setup;
using Sholto.App.Setup.Flow;

namespace Sholto.Setup.Cli;

/// <summary>Builds the one install flow with this OS's leaves.</summary>
public interface ISetupFlowFactory
{
    /// <summary>The flow for <paramref name="request"/>: its console may ask questions only when the request does not
    /// say <c>--yes</c> and a person is at a terminal.</summary>
    ISetupFlow Create(SetupRequest request);
}
