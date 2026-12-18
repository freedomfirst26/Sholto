using Avalonia.Interactivity;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Which star (1 to 5) of a <see cref="StarRatingControl"/> was clicked.</summary>
public sealed class StarClickedEventArgs(RoutedEvent routedEvent, int star) : RoutedEventArgs(routedEvent)
{
    public int Star { get; } = star;
}
