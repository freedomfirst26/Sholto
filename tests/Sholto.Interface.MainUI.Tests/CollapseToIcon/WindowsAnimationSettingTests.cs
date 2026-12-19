using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.TestSupport.Platform;

namespace Sholto.Interface.MainUI.Tests.CollapseToIcon;

public sealed class WindowsAnimationSettingTests
{
    [WindowsOnlyFact("reads user32")]
    public void Reads_the_animation_effects_switch()
        => Assert.Contains(new WindowsAnimationSetting().Read(), new[] { "true", "false" });

    [LinuxOnlyFact("user32 is absent")]
    public void Off_Windows_it_reads_nothing()
        => Assert.Null(new WindowsAnimationSetting().Read());
}
