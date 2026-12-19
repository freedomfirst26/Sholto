using Xunit;

namespace Sholto.TestSupport.Platform;

/// <summary>A <see cref="TheoryAttribute"/> that runs on Windows only and is reported skipped, with
/// <paramref name="reason"/>, everywhere else. A separate type from <see cref="WindowsOnlyFactAttribute"/>
/// because xunit discovers theories through their own discoverer.</summary>
public sealed class WindowsOnlyTheoryAttribute : TheoryAttribute
{
    public WindowsOnlyTheoryAttribute(string reason)
    {
        if (!OperatingSystem.IsWindows()) Skip = reason;
    }
}
