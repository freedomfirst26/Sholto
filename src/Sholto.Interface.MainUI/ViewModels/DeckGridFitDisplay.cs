using Avalonia.Threading;

namespace Sholto.Interface.MainUI.ViewModels;

public sealed class DeckGridFitDisplay(bool enabled, IGridFitMarkFactory marks, double thresholdMs) : IDeckGridFitDisplay
{
    private readonly bool _enabled = enabled;
    private readonly IGridFitMarkFactory _marks = marks;
    private readonly double _thresholdSec = thresholdMs / 1000.0;
    private (double Start, double End)[] _current = [];
    private CancellationTokenSource? _cts;

    public (double Start, double End)[] Marks => _current;

    public event Action? Changed;

    public void Update(double[]? rawBeats, double firstDownbeatSec, double barPeriodSec, int totalBars)
    {
        if (!_enabled) return;
        _cts?.Cancel();
        var cts = _cts = new CancellationTokenSource();
        Task.Run(() =>
        {
            var next = rawBeats is null ? [] : _marks.Create(rawBeats, firstDownbeatSec, barPeriodSec, totalBars, _thresholdSec);
            if (cts.IsCancellationRequested) return;
            Dispatcher.UIThread.Post(() =>
            {
                if (cts.IsCancellationRequested) return;
                _current = next;
                Changed?.Invoke();
            });
        });
    }
}
