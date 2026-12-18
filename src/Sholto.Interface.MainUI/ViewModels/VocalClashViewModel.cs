using System.ComponentModel;
using System.Globalization;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>See <see cref="IVocalClashViewModel"/>. Fed by the App's <see cref="VocalClashWarning"/> (replayed on subscribe); the strings are rebuilt only when the warning changes.</summary>
public sealed class VocalClashViewModel : IVocalClashViewModel, IEventHandler<VocalClashWarning>
{
    private VocalClashWarning _warning;
    private string _text = string.Empty;
    private string _tooltip = string.Empty;

    public VocalClashViewModel(IEventSubscriber subscriber)
    {
        subscriber.Subscribe<VocalClashWarning>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsShown => _warning.State != VocalClashState.None;
    public VocalClashSeverity Severity => _warning.State switch
    {
        VocalClashState.Unknown => VocalClashSeverity.Unknown,
        VocalClashState.Soon or VocalClashState.Now => VocalClashSeverity.Error,
        _ => VocalClashSeverity.Warn,
    };
    public bool IsUnknown => Severity == VocalClashSeverity.Unknown;
    public bool IsWarn => Severity == VocalClashSeverity.Warn;
    public bool IsError => Severity == VocalClashSeverity.Error;
    public bool IsHollow => _warning.State is VocalClashState.Potential or VocalClashState.Unknown;
    public bool IsPulsing => _warning.State is VocalClashState.Soon or VocalClashState.Now;
    public bool PulseFast => _warning.State == VocalClashState.Now;
    public bool PulseSlow => _warning.State == VocalClashState.Soon;
    public string Text => _text;
    public string Tooltip => _tooltip;

    void IEventHandler<VocalClashWarning>.Handle(in VocalClashWarning e)
    {
        var old = _warning;
        if (e == old) return;
        _warning = e;
        RebuildStrings();
        Notify(nameof(Text));
        Notify(nameof(Tooltip));

        if (e.State == old.State) return;
        Notify(nameof(IsShown));
        Notify(nameof(Severity));
        Notify(nameof(IsUnknown));
        Notify(nameof(IsWarn));
        Notify(nameof(IsError));
        Notify(nameof(IsHollow));
        Notify(nameof(IsPulsing));
        Notify(nameof(PulseFast));
        Notify(nameof(PulseSlow));
    }

    private void RebuildStrings()
    {
        var w = _warning;
        var countdown = w.BeatsToClash > 0 ? Count(w.BeatsToClash, "BEAT") : Count(w.BarsToClash, "BAR");
        var length = Count(w.ClashBars, "BAR");
        switch (w.State)
        {
            case VocalClashState.Unknown:
                _text = "NO VOCAL MAP";
                _tooltip = "Deck " + w.UnknownDeck + " has no vocal map yet (its stems are not ready), so clashes cannot be predicted";
                break;
            case VocalClashState.Potential:
                _text = "VOX MUTED · CLASH IN " + countdown;
                _tooltip = "One deck's vocal is muted or faded out. If it comes back, the vocals clash in " + countdown.ToLowerInvariant() + ", for " + length.ToLowerInvariant();
                break;
            case VocalClashState.Ahead:
            case VocalClashState.Soon:
                _text = "VOCAL CLASH IN " + countdown;
                _tooltip = "Both decks' vocals overlap in " + countdown.ToLowerInvariant() + ", for " + length.ToLowerInvariant();
                break;
            case VocalClashState.Now:
                _text = "VOCALS CLASHING · " + length;
                _tooltip = "Both vocals are playing over each other now, for another " + length.ToLowerInvariant();
                break;
            default:
                _text = string.Empty;
                _tooltip = string.Empty;
                break;
        }
    }

    private string Count(int n, string unit) => n.ToString(CultureInfo.InvariantCulture) + " " + unit + (n == 1 ? string.Empty : "S");

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
