namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>How long a toast stays up: runs the given action once it is time to hide the toast.
/// The action may run on any thread.</summary>
public interface IToastDelay
{
    void After(Action elapsed);
}
