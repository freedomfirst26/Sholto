using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>A search column store held in memory, counting saves.</summary>
public sealed class MemorySearchColumnStore(string? saved = null) : ISearchColumnStore
{
    public string? Saved { get; private set; } = saved;
    public int Saves { get; private set; }

    public string? Load() => Saved;

    public void Save(string value)
    {
        Saved = value;
        Saves++;
    }
}
