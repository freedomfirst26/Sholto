using Sholto.App.Setup.Flow;
using Sholto.Setup.Cli;

namespace Sholto.App.Setup.Tests.Cli;

/// <summary>Hands out one <see cref="RecordingSetupFlow"/> and keeps the requests it was asked for.</summary>
public sealed class RecordingSetupFlowFactory : ISetupFlowFactory
{
    private readonly List<SetupRequest> _requests = [];

    public RecordingSetupFlow Flow { get; } = new();

    public IReadOnlyList<SetupRequest> Requests => _requests;

    public ISetupFlow Create(SetupRequest request)
    {
        _requests.Add(request);
        return Flow;
    }
}
