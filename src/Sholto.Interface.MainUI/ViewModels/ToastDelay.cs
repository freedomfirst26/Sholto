namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The real wait: a toast stays up for 1.8 seconds.</summary>
public sealed class ToastDelay : IToastDelay
{
    private const int ToastMilliseconds = 1800;

    public void After(Action elapsed) =>
        Task.Delay(ToastMilliseconds).ContinueWith(_ => elapsed(), TaskScheduler.Default);
}
