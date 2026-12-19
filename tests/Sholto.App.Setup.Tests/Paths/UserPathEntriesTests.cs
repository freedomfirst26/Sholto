using Sholto.App.Setup.Paths;

namespace Sholto.App.Setup.Tests.Paths;

public class UserPathEntriesTests
{
    private readonly UserPathEntries _entries = new();

    [Fact]
    public void It_appends_the_folder_and_keeps_variables_literal() =>
        Assert.Equal(@"%USERPROFILE%\bin;C:\x;C:\FF\bin", _entries.WithFolder(@"%USERPROFILE%\bin;C:\x", @"C:\FF\bin"));

    [Fact]
    public void A_folder_already_there_in_another_case_with_a_trailing_backslash_needs_no_change() =>
        Assert.Null(_entries.WithFolder(@"C:\x;c:\FF\bin\", @"C:\FF\bin"));

    [Fact]
    public void A_folder_already_there_behind_a_variable_needs_no_change()
    {
        const string variable = "SHOLTO_USER_PATH_ENTRIES_TEST";
        Environment.SetEnvironmentVariable(variable, @"C:\Tools");
        try
        {
            Assert.Null(_entries.WithFolder($@"%{variable}%\ffmpeg\bin", @"C:\Tools\ffmpeg\bin"));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    [Fact]
    public void An_empty_value_becomes_just_the_folder() =>
        Assert.Equal(@"C:\FF\bin", _entries.WithFolder("", @"C:\FF\bin"));

    [Fact]
    public void Empty_entries_are_dropped() =>
        Assert.Equal(@"C:\x;C:\FF\bin", _entries.WithFolder(@";C:\x;;", @"C:\FF\bin"));
}
