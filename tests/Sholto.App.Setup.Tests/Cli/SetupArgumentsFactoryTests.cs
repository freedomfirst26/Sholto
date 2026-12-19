using Sholto.App.GpuPack;
using Sholto.Setup.Cli;

namespace Sholto.App.Setup.Tests.Cli;

public sealed class SetupArgumentsFactoryTests
{
    private readonly SetupArgumentsFactory _factory = new(GpuPackOs.Linux);

    private SetupRequest Read(params string[] args) => _factory.Create(args, besideSholto: false, sholtoDir: null);

    [Fact]
    public void No_verb_beside_Sholto_is_deps() =>
        Assert.Equal(SetupVerb.Deps, _factory.Create([], besideSholto: true, sholtoDir: null).Verb);

    [Fact]
    public void No_verb_elsewhere_is_install() => Assert.Equal(SetupVerb.Install, Read().Verb);

    [Theory]
    [InlineData("install", SetupVerb.Install)]
    [InlineData("deps", SetupVerb.Deps)]
    [InlineData("verify", SetupVerb.Verify)]
    [InlineData("check-pins", SetupVerb.CheckPins)]
    [InlineData("help", SetupVerb.Help)]
    [InlineData("--help", SetupVerb.Help)]
    [InlineData("-h", SetupVerb.Help)]
    public void Each_verb_is_read(string arg, SetupVerb verb) => Assert.Equal(verb, Read(arg).Verb);

    [Fact]
    public void A_verb_beside_Sholto_wins() =>
        Assert.Equal(SetupVerb.Install, _factory.Create(["install"], besideSholto: true, sholtoDir: null).Verb);

    [Fact]
    public void Nothing_set_means_the_defaults()
    {
        var request = Read("install");
        Assert.Equal(new SetupRequest(SetupVerb.Install, null, null, false, false, false, false, GpuPackOs.Linux), request);
    }

    [Fact]
    public void Dir_is_read() => Assert.Equal("/opt/sholto", Read("install", "--dir", "/opt/sholto").Dir);

    [Fact]
    public void Tag_is_read() => Assert.Equal("v1.5.0-rc.1", Read("--tag", "v1.5.0-rc.1", "install").Tag);

    [Theory]
    [InlineData("--yes")]
    [InlineData("-y")]
    public void Yes_is_read(string arg) => Assert.True(Read(arg).AssumeYes);

    [Fact]
    public void No_gpu_is_read() => Assert.True(Read("--no-gpu").NoGpu);

    [Fact]
    public void No_stems_is_read() => Assert.True(Read("verify", "--no-stems").NoStems);

    [Fact]
    public void No_run_is_read() => Assert.True(Read("--no-run").NoRun);

    [Theory]
    [InlineData("linux", GpuPackOs.Linux)]
    [InlineData("windows", GpuPackOs.Windows)]
    public void Os_is_read(string value, GpuPackOs os) => Assert.Equal(os, Read("check-pins", "--os", value).PinsOs);

    [Fact]
    public void Os_defaults_to_this_os() =>
        Assert.Equal(GpuPackOs.Windows, new SetupArgumentsFactory(GpuPackOs.Windows).Create(["check-pins"], false, null).PinsOs);

    [Fact]
    public void Help_beats_a_verb() => Assert.Equal(SetupVerb.Help, Read("install", "--help").Verb);

    [Fact]
    public void Dir_beats_SHOLTO_DIR() =>
        Assert.Equal("/from/option", _factory.Create(["--dir", "/from/option"], false, "/from/variable").Dir);

    [Fact]
    public void SHOLTO_DIR_is_the_fallback() =>
        Assert.Equal("/from/variable", _factory.Create(["install"], false, "/from/variable").Dir);

    [Fact]
    public void An_empty_SHOLTO_DIR_is_unset() => Assert.Null(_factory.Create(["install"], false, "").Dir);

    [Theory]
    [InlineData("--dir")]
    [InlineData("--tag")]
    [InlineData("--os")]
    public void A_missing_value_is_a_usage_error(string option)
    {
        var error = Assert.Throws<SetupUsageException>(() => Read("install", option));
        Assert.Equal($"{option} needs a value", error.Message);
        Assert.Throws<SetupUsageException>(() => Read(option, "--yes"));
    }

    [Fact]
    public void An_unknown_option_is_a_usage_error() =>
        Assert.Equal("unknown option --fast", Assert.Throws<SetupUsageException>(() => Read("--fast")).Message);

    [Fact]
    public void An_unknown_verb_is_a_usage_error() =>
        Assert.Equal("unknown command update", Assert.Throws<SetupUsageException>(() => Read("update")).Message);

    [Fact]
    public void Two_verbs_are_a_usage_error() => Assert.Throws<SetupUsageException>(() => Read("install", "deps"));

    [Fact]
    public void Os_must_be_linux_or_windows() =>
        Assert.Equal("--os must be linux or windows, not macos",
            Assert.Throws<SetupUsageException>(() => Read("check-pins", "--os", "macos")).Message);
}
