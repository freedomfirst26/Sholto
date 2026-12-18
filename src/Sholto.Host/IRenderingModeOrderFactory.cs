using Avalonia;

namespace Sholto.Host;

interface IRenderingModeOrderFactory
{
    X11RenderingMode[] Create(string? requested);
}
