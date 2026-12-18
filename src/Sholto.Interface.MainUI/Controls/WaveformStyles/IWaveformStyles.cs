namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>The waveform styles the DJ can choose between, in the order the wizard offers them.</summary>
public interface IWaveformStyles
{
    IReadOnlyList<IWaveformStyleStrategy> All { get; }

    /// <summary>The style used when nothing was chosen: RGB.</summary>
    IWaveformStyleStrategy Default { get; }

    /// <summary>The style with that <see cref="IWaveformStyleStrategy.Id"/>, or <see cref="Default"/>
    /// when the id is null or unknown (e.g. a saved id from a build that had a style this one lacks).</summary>
    IWaveformStyleStrategy ById(string? id);

    /// <summary>Whether the DJ may choose this style (the default is always allowed). Disabled styles are still in
    /// <see cref="All"/>, so the wizard can list them greyed out.</summary>
    bool IsEnabled(IWaveformStyleStrategy style);

    /// <summary>Like <see cref="ById"/>, but a style that is not enabled also gives <see cref="Default"/>: how a saved
    /// choice is applied.</summary>
    IWaveformStyleStrategy EnabledById(string? id);
}
