namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Default <see cref="IWaveformStyles"/>. The first style given is the default.</summary>
public sealed class WaveformStyles : IWaveformStyles
{
    private readonly HashSet<string>? _enabled;

    /// <param name="enabledIds">Ids that may be chosen; null means every style.</param>
    public WaveformStyles(IReadOnlyList<IWaveformStyleStrategy> all, IEnumerable<string>? enabledIds = null)
    {
        if (all.Count == 0) throw new ArgumentException("At least one waveform style is required.", nameof(all));
        All = all;
        _enabled = enabledIds is null ? null : [.. enabledIds];
    }

    public IReadOnlyList<IWaveformStyleStrategy> All { get; }

    public IWaveformStyleStrategy Default => All[0];

    public IWaveformStyleStrategy ById(string? id) =>
        All.FirstOrDefault(s => s.Id == id) ?? Default;

    public bool IsEnabled(IWaveformStyleStrategy style) =>
        _enabled is null || ReferenceEquals(style, Default) || _enabled.Contains(style.Id);

    public IWaveformStyleStrategy EnabledById(string? id)
    {
        var style = ById(id);
        return IsEnabled(style) ? style : Default;
    }
}
