namespace Sholto.App.Setup.Output;

/// <summary>Everything sholto-setup says to, and asks of, the person running it.</summary>
public interface ISetupConsole
{
    /// <summary>Starts a new step.</summary>
    void Heading(string text);

    /// <summary>Something succeeded.</summary>
    void Ok(string text);

    /// <summary>Plain information.</summary>
    void Info(string text);

    /// <summary>Something optional failed or needs the person's attention.</summary>
    void Warn(string text);

    /// <summary>True when there is a person to answer: a terminal, not CI, not <c>--yes</c>.</summary>
    bool CanAsk { get; }

    /// <summary>Asks a yes/no question. The default answer is No, and it is No whenever <see cref="CanAsk"/> is false.</summary>
    bool Confirm(string question);
}
