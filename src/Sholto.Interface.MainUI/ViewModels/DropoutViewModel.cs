using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Counts <see cref="AudioDropout"/> events. While one is recent, a timer (off the app thread; each tick posts back) re-checks
/// the flash and the count, so they age out; with none recent the timer is off.</summary>
public sealed class DropoutViewModel : IDropoutViewModel, IEventHandler<AudioDropout>, IDisposable
{
    private readonly IAppThread _appThread;
    private readonly TimeProvider _time;
    private readonly DropoutDisplayOptions _options;
    private readonly List<DateTimeOffset> _recent = [];
    private readonly IDisposable _subscription;
    private DateTimeOffset? _last;
    private ITimer? _timer;
    private bool _flashing;

    public DropoutViewModel(IEventSubscriber subscriber, IAppThread appThread, TimeProvider time, IOptions<DropoutDisplayOptions> options)
    {
        _appThread = appThread;
        _time = time;
        _options = options.Value;
        _subscription = subscriber.Subscribe<AudioDropout>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsFlashing => _flashing;
    public bool HasRecent => _recent.Count > 0;
    public string CountText => _recent.Count.ToString();
    public string Tooltip => _last is not { } last ? "Audio dropouts: none"
        : _recent.Count == 0 ? $"Audio dropouts: none in the last minute (last at {last.ToLocalTime():HH:mm:ss})"
        : $"Audio dropouts: {_recent.Count} in the last minute (last at {last.ToLocalTime():HH:mm:ss})";

    void IEventHandler<AudioDropout>.Handle(in AudioDropout e)
    {
        _recent.Add(e.At);
        _last = e.At;
        _timer ??= _time.CreateTimer(_ => _appThread.Post(Refresh), null, _options.RefreshInterval, _options.RefreshInterval);
        Refresh();
    }

    /// <summary>Drops the dropouts that left the window, turns the flash off when it is over, and stops the timer when nothing is recent.</summary>
    internal void Refresh()
    {
        var now = _time.GetUtcNow();
        _recent.RemoveAll(at => now - at >= _options.CountWindow);
        _flashing = _last is { } last && now - last < _options.FlashDuration;
        if (!_flashing && _recent.Count == 0)
        {
            _timer?.Dispose();
            _timer = null;
        }
        Notify(nameof(IsFlashing));
        Notify(nameof(HasRecent));
        Notify(nameof(CountText));
        Notify(nameof(Tooltip));
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _subscription.Dispose();
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
