using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels.Naming;

/// <summary>The inline name field for a new crate or tag: open it, type, Enter to create, Esc to cancel.</summary>
public interface INewNameEntry : INotifyPropertyChanged
{
    bool IsOpen { get; }

    NewNameKind Kind { get; }

    /// <summary>"NEW CRATE" or "NEW TAG".</summary>
    string Heading { get; }

    string Watermark { get; }

    /// <summary>The typed name. Typing clears the error.</summary>
    string Text { get; set; }

    /// <summary>Why the name was refused; null while there is nothing to say.</summary>
    string? Error { get; }

    /// <summary>The name was accepted and the command sent; the field has closed.</summary>
    event Action? Created;

    /// <summary>Open the field for a new crate or tag; with a track, that track goes into it once made.</summary>
    void Begin(NewNameKind kind, Guid? trackId = null);

    /// <summary>Check the name (empty, too long, already taken) and, when it is fine, create it. Awaitable for tests.</summary>
    Task ConfirmAsync();

    void Confirm();

    /// <summary>Close without creating anything.</summary>
    void Cancel();
}
