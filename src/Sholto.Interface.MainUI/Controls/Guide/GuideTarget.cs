using Avalonia;
using Avalonia.Controls;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Marks a control the guide can point at, as <c>DeviceLayout</c> marks a shape on the Faceplate.
/// A tour step names a target by (<see cref="IdProperty"/>, <see cref="DeckProperty"/>), and the locator walks the
/// visual tree for the first visible control that carries both. Static only because Avalonia attached-property
/// registration is framework-forced.</summary>
public static class GuideTarget
{
    /// <summary>The target id, e.g. <c>deck.bpm</c> or <c>library.list</c>. Not inherited: only the marked control
    /// is the target.</summary>
    public static readonly AttachedProperty<string?> IdProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>("Id", typeof(GuideTarget));

    /// <summary>0 or 1 for a per-deck target; -1 (the default) for a global one. Inherited, so setting it once on a
    /// <c>DeckView</c> tells every target inside which deck it belongs to.</summary>
    public static readonly AttachedProperty<int> DeckProperty =
        AvaloniaProperty.RegisterAttached<Control, int>("Deck", typeof(GuideTarget), defaultValue: -1, inherits: true);

    public static string? GetId(Control c) => c.GetValue(IdProperty);
    public static void SetId(Control c, string? v) => c.SetValue(IdProperty, v);
    public static int GetDeck(Control c) => c.GetValue(DeckProperty);
    public static void SetDeck(Control c, int v) => c.SetValue(DeckProperty, v);
}
