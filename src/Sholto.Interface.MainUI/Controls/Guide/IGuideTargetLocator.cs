using Avalonia;

namespace Sholto.Interface.MainUI.Controls.Guide;

/// <summary>Finds a <see cref="GuideTarget"/>-marked control under <c>root</c> and measures it.</summary>
public interface IGuideTargetLocator
{
    /// <summary>The rect of the first visible, non-zero-sized control under <paramref name="root"/> whose
    /// <see cref="GuideTarget.IdProperty"/> is <paramref name="id"/> and whose inherited
    /// <see cref="GuideTarget.DeckProperty"/> is <paramref name="deck"/> (-1 matches any deck), in
    /// <paramref name="relativeTo"/>'s coordinates (DIPs). Null when there is no such control.</summary>
    Rect? Locate(Visual root, Visual relativeTo, string id, int deck);
}
