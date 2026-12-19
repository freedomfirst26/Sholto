using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Walks the visual tree under the root (the root included) for the first visible, non-zero-sized control
/// marked with the asked <see cref="GuideTarget"/> id and deck, and measures it in the layer's coordinates.</summary>
public sealed class GuideTargetLocator : IGuideTargetLocator
{
    public Rect? Locate(Visual root, Visual relativeTo, string id, int deck)
    {
        foreach (var visual in Candidates(root))
        {
            if (visual is not Control control || GuideTarget.GetId(control) != id)
                continue;
            if (deck != -1 && GuideTarget.GetDeck(control) != deck)
                continue;
            if (!control.IsEffectivelyVisible || control.Bounds.Width <= 0 || control.Bounds.Height <= 0)
                continue;

            var topLeft = control.TranslatePoint(default, relativeTo);
            return topLeft is { } point ? new Rect(point, control.Bounds.Size) : null;
        }
        return null;
    }

    private IEnumerable<Visual> Candidates(Visual root)
    {
        yield return root;
        foreach (var visual in root.GetVisualDescendants())
            yield return visual;
    }
}
