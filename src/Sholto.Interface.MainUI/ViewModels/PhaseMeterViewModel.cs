using System.ComponentModel;
using System.Globalization;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>See <see cref="IPhaseMeterViewModel"/>. Fed by the App's <see cref="PhaseMeterFrame"/>, replayed on subscribe.
/// The strings are rebuilt only when the rounded millisecond value, its sign or <c>HasOffset</c> changes, so a steady
/// frame allocates nothing.</summary>
public sealed class PhaseMeterViewModel : IPhaseMeterViewModel, IEventHandler<PhaseMeterFrame>
{
    /// <summary>The same value as the meter control's default TightMs: inside it the tooltip says "In time".</summary>
    private const int InTimeMs = 10;
    private const string NoGridTooltip = "Needs a beat grid on both decks";

    private PhaseMeterFrame _frame;
    private int _roundedMs;
    private string _text = string.Empty;
    private string _tooltip = NoGridTooltip;

    public PhaseMeterViewModel(IEventSubscriber subscriber)
    {
        subscriber.Subscribe<PhaseMeterFrame>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Deck1BeatInBar => _frame.Deck1BeatInBar;
    public int Deck1BeatsPerBar => _frame.Deck1BeatsPerBar;
    public int Deck2BeatInBar => _frame.Deck2BeatInBar;
    public int Deck2BeatsPerBar => _frame.Deck2BeatsPerBar;
    public bool HasOffset => _frame.HasOffset;
    public double OffsetBeats => _frame.OffsetBeats;
    public double OffsetMs => _frame.OffsetMs;
    public int NudgedDeck => _frame.NudgedDeck;
    public bool Locked => _frame.Locked;
    public bool ShowMeter => _frame.BothPlaying || _frame.Locked;
    public string OffsetText => _text;
    public string OffsetTooltip => _tooltip;

    void IEventHandler<PhaseMeterFrame>.Handle(in PhaseMeterFrame e)
    {
        var old = _frame;
        _frame = e;

        if (e.Deck1BeatInBar != old.Deck1BeatInBar) Notify(nameof(Deck1BeatInBar));
        if (e.Deck1BeatsPerBar != old.Deck1BeatsPerBar) Notify(nameof(Deck1BeatsPerBar));
        if (e.Deck2BeatInBar != old.Deck2BeatInBar) Notify(nameof(Deck2BeatInBar));
        if (e.Deck2BeatsPerBar != old.Deck2BeatsPerBar) Notify(nameof(Deck2BeatsPerBar));
        if (e.HasOffset != old.HasOffset) Notify(nameof(HasOffset));
        if (e.OffsetBeats != old.OffsetBeats) Notify(nameof(OffsetBeats));
        if (e.OffsetMs != old.OffsetMs) Notify(nameof(OffsetMs));
        if (e.NudgedDeck != old.NudgedDeck) Notify(nameof(NudgedDeck));
        if (e.Locked != old.Locked) Notify(nameof(Locked));
        if ((e.BothPlaying || e.Locked) != (old.BothPlaying || old.Locked)) Notify(nameof(ShowMeter));

        int rounded = (int)Math.Round(e.OffsetMs);
        if (e.HasOffset == old.HasOffset && rounded == _roundedMs && e.NudgedDeck == old.NudgedDeck && e.Locked == old.Locked) return;
        _roundedMs = rounded;
        RebuildStrings(e.HasOffset, rounded, e.NudgedDeck, e.Locked);
        Notify(nameof(OffsetText));
        Notify(nameof(OffsetTooltip));
    }

    private void RebuildStrings(bool hasOffset, int rounded, int nudgedDeck, bool locked)
    {
        if (!hasOffset)
        {
            _text = string.Empty;
            _tooltip = NoGridTooltip;
            return;
        }
        string ms = Math.Abs(rounded).ToString(CultureInfo.InvariantCulture);
        _text = (rounded < 0 ? "-" : "+") + ms + " ms";
        // The arrow is mirrored for the right-hand deck, so the sign already matches the physical direction.
        _tooltip = locked ? "Locked: held in time" : Math.Abs(rounded) <= InTimeMs ? "Downbeats in time"
            : "Nudge deck " + nudgedDeck + (rounded > 0 ? " right " : " left ") + ms + " ms to the downbeat";
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
