using Avalonia.Input;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The number keys that rate a song.</summary>
public static class RatingKeyExtensions
{
    /// <summary>0 to 5 for the digit keys 0 to 5 (top row or number pad); null for any other key.</summary>
    public static int? Stars(this Key key) => key switch
    {
        Key.D0 or Key.NumPad0 => 0,
        Key.D1 or Key.NumPad1 => 1,
        Key.D2 or Key.NumPad2 => 2,
        Key.D3 or Key.NumPad3 => 3,
        Key.D4 or Key.NumPad4 => 4,
        Key.D5 or Key.NumPad5 => 5,
        _ => null,
    };
}
