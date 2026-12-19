using Sholto.Interface.MainUI.ViewModels;
using Sholto.TestSupport;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The toast hides itself a moment after it is shown, and the clear comes back through the app
/// thread rather than being set from the thread the wait ran on.</summary>
public class ToastViewModelTests
{
    [Fact]
    public void A_toast_clears_only_through_the_app_thread()
    {
        var thread = new QueuedAppThread();
        var delay = new HandDelay();
        var toast = new ToastViewModel(thread, delay);

        toast.Show("Hi");

        Assert.Equal("Hi", toast.Toast);
        Assert.True(toast.HasToast);
        Assert.Equal(0, thread.Pending);

        delay.Elapse();

        Assert.Equal(1, thread.Pending);
        Assert.Equal("Hi", toast.Toast);

        thread.Drain();

        Assert.Null(toast.Toast);
        Assert.False(toast.HasToast);
    }

    /// <summary>A wait that ends when the test says so: Elapse runs the stored action synchronously.</summary>
    private sealed class HandDelay : IToastDelay
    {
        private Action? _elapsed;

        public void After(Action elapsed) => _elapsed = elapsed;

        public void Elapse() => _elapsed!();
    }
}
