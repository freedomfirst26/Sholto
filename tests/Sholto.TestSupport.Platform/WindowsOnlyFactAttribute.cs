using Xunit;

namespace Sholto.TestSupport.Platform;

/// <summary>A <see cref="FactAttribute"/> that runs on Windows only and is reported skipped, with
/// <paramref name="reason"/>, everywhere else. The reason says what ties the test to Windows.</summary>
public sealed class WindowsOnlyFactAttribute : FactAttribute
{
    public WindowsOnlyFactAttribute(string reason)
    {
        if (!OperatingSystem.IsWindows()) Skip = reason;
    }
}
