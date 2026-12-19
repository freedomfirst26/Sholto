using SoundFlow.Backends.MiniAudio.Enums;

namespace Sholto.Host.Tests;

public class PriorityOptionsFactoryTests
{
    private static Func<string, string?> Env(string name, string? value) => key => key == name ? value : null;

    [Theory]
    [InlineData(null, true)]
    [InlineData("1", true)]
    [InlineData("0", false)]
    public void Audio_priority_is_off_only_for_zero(string? value, bool enabled) =>
        Assert.Equal(enabled, new AudioPriorityOptionsFactory(Env("SHOLTO_AUDIO_PRIORITY", value)).Create().Enabled);

    [Theory]
    [InlineData(null, true)]
    [InlineData("1", true)]
    [InlineData("0", false)]
    public void Background_priority_is_off_only_for_zero(string? value, bool enabled) =>
        Assert.Equal(enabled, new BackgroundWorkOptionsFactory(Env("SHOLTO_BACKGROUND_PRIORITY", value)).Create().Enabled);

    [Theory]
    [InlineData(null, 20)]
    [InlineData("32", 32)]
    [InlineData("43", 43)]
    [InlineData("abc", 20)]
    [InlineData("1", 20)]
    [InlineData("9999", 20)]
    public void Period_is_replaced_only_by_a_sane_whole_number(string? value, int expected) =>
        Assert.Equal(expected, new AudioOutputOptionsFactory(Env("SHOLTO_AUDIO_PERIOD_MS", value), windows: false).Create().PeriodMs);

    [Theory]
    [InlineData(true, "exclusive", ShareMode.Exclusive)]
    [InlineData(true, "EXCLUSIVE", ShareMode.Exclusive)]
    [InlineData(true, "shared", ShareMode.Shared)]
    [InlineData(true, null, ShareMode.Shared)]
    [InlineData(false, "exclusive", ShareMode.Shared)]
    public void Exclusive_share_mode_is_read_on_Windows_only(bool windows, string? value, ShareMode expected) =>
        Assert.Equal(expected, new AudioOutputOptionsFactory(Env("SHOLTO_AUDIO_SHARE_MODE", value), windows).Create().ShareMode);
}
