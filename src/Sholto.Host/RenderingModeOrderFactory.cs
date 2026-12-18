using Avalonia;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sholto.Host;

/// <summary>
/// Builds the X11 rendering-mode order. The default is Egl, Glx, Software. A Vulkan driver hang never throws,
/// so Avalonia never falls back and the window stays blank (seen on v1.4.0, NVIDIA RTX 3070, GPU memory nearly
/// full); Vulkan is therefore opt-in only, via SHOLTO_RENDERER=vulkan. Egl stays first because Avalonia's own
/// default { Glx, Software } often silently falls back to Software on NVIDIA proprietary.
/// </summary>
sealed class RenderingModeOrderFactory : IRenderingModeOrderFactory
{
    private readonly X11RenderingMode[] DefaultOrder =
    {
        X11RenderingMode.Egl,
        X11RenderingMode.Glx,
        X11RenderingMode.Software,
    };

    /// <summary>The chosen mode first (vulkan|egl|glx|software, case-insensitive), then the default order without duplicates. Anything else gives the default.</summary>
    public X11RenderingMode[] Create(string? requested)
    {
        X11RenderingMode? first = requested?.Trim().ToLowerInvariant() switch
        {
            "vulkan" => X11RenderingMode.Vulkan,
            "egl" => X11RenderingMode.Egl,
            "glx" => X11RenderingMode.Glx,
            "software" => X11RenderingMode.Software,
            _ => null,
        };
        if (first is null)
            return DefaultOrder.ToArray();
        var order = new List<X11RenderingMode> { first.Value };
        order.AddRange(DefaultOrder.Where(m => m != first.Value));
        return order.ToArray();
    }
}
