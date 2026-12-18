using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The resources dot's state, taken only from the App's <see cref="ResourcesChanged"/> (replayed on subscribe).</summary>
public sealed class ResourcesViewModel : IResourcesViewModel, IEventHandler<ResourcesChanged>
{
    private bool _available;
    private ResourceLevel _level;
    private string _tooltip = "";

    public ResourcesViewModel(IEventSubscriber subscriber) => subscriber.Subscribe<ResourcesChanged>(this);

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsAvailable => _available;
    public bool IsWarning => _level == ResourceLevel.Warning;
    public bool IsCritical => _level == ResourceLevel.Critical;
    public string Tooltip => _tooltip;

    void IEventHandler<ResourcesChanged>.Handle(in ResourcesChanged e)
    {
        _available = true;
        _level = e.Level;
        _tooltip = $"CPU {e.CpuPercent}% · Memory {e.MemoryUsedPercent}% used";
        Notify(nameof(IsAvailable));
        Notify(nameof(IsWarning));
        Notify(nameof(IsCritical));
        Notify(nameof(Tooltip));
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
