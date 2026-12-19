using Sholto.App.Setup.Archives;

namespace Sholto.App.Setup.Tests.Archives;

public sealed class GlobRegexFactoryTests
{
    private readonly GlobRegexFactory _factory = new();

    [Theory]
    [InlineData("nvidia/cudnn/lib/libcudnn.so.9", true)]
    [InlineData("nvidia/cu13/lib/libcudart.so.13", true)]
    [InlineData("nvidia/lib/libcudart.so.13", true)]
    [InlineData("nvidia/cudnn/include/cudnn.h", false)]
    [InlineData("other/cudnn/lib/libcudnn.so.9", false)]
    public void Shared_library_glob_reaches_any_depth(string path, bool expected) =>
        Assert.Equal(expected, _factory.Create("nvidia/**/lib/*.so*").IsMatch(path));

    [Theory]
    [InlineData("nvidia/cu13/bin/x86_64/cudart64_13.dll", true)]
    [InlineData("nvidia/cudnn/bin/cudnn64_9.dll", true)]
    [InlineData("nvidia/cudnn/bin/cudnn64_9.lib", false)]
    [InlineData("nvidia/cudnn/include/cudnn64_9.dll", false)]
    public void Dll_glob_reaches_nested_bin_folders(string path, bool expected) =>
        Assert.Equal(expected, _factory.Create("nvidia/**/bin/**/*.dll").IsMatch(path));

    [Theory]
    [InlineData("runtimes/linux-x64/native/libonnxruntime.so", true)]
    [InlineData("runtimes/linux-x64/native/libonnxruntime.so.1", false)]
    [InlineData("prefix/runtimes/linux-x64/native/libonnxruntime.so", false)]
    [InlineData("runtimes/linux-x64/native/libonnxruntimexso", false)]
    public void An_exact_path_matches_only_itself(string path, bool expected) =>
        Assert.Equal(expected, _factory.Create("runtimes/linux-x64/native/libonnxruntime.so").IsMatch(path));

    [Theory]
    [InlineData("a/b.so", true)]
    [InlineData("a/bc.so", false)]
    [InlineData("a//.so", false)]
    public void A_question_mark_is_one_character_within_a_folder(string path, bool expected) =>
        Assert.Equal(expected, _factory.Create("a/?.so").IsMatch(path));
}
