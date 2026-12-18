using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The vocal-clash badge in the sync strip, right of the offset text.</summary>
public interface IVocalClashViewModel : INotifyPropertyChanged
{
    /// <summary>Any state but None.</summary>
    bool IsShown { get; }

    VocalClashSeverity Severity { get; }

    bool IsUnknown { get; }
    bool IsWarn { get; }
    bool IsError { get; }

    /// <summary>Drawn as an outline only: the clash is ahead but one deck's vocal is silenced (potential), or there is no vocal map.</summary>
    bool IsHollow { get; }

    /// <summary>The badge pulses: slowly (1 Hz) when the clash is soon, quickly (2 Hz) when it is under way.</summary>
    bool IsPulsing { get; }
    bool PulseFast { get; }
    bool PulseSlow { get; }

    /// <summary>The words on the badge, e.g. "VOCAL CLASH IN 8 BARS".</summary>
    string Text { get; }

    /// <summary>The full sentence for the hover.</summary>
    string Tooltip { get; }
}
