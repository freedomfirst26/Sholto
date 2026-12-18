using Sholto.Data;

namespace Sholto.App;

/// <summary>Executes the BEAT arrow commands: halve or double the selected beat effect's length. Depends only on <see cref="IBeatFxLengths"/>.</summary>
public sealed class BeatFxCommandHandlers(IBeatFxLengths lengths) : ICommandHandler<ChangeBeatFxLength>
{
    private readonly IBeatFxLengths _lengths = lengths;

    public void Handle(in ChangeBeatFxLength command) => _lengths.Step(command.Deck, command.Steps);
}
