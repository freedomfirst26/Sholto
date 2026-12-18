using Sholto.Interface.MainUI.ViewModels.Naming;

namespace Sholto.Interface.MainUI.Tests;

public class NewNameValidatorTests
{
    private readonly NewNameValidator _validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_or_blank_name_is_refused(string? raw)
    {
        var check = _validator.Check(raw, []);
        Assert.Equal(NewNameProblem.Empty, check.Problem);
        Assert.Null(check.Name);
    }

    [Fact]
    public void A_name_is_trimmed_and_its_inner_spaces_collapsed()
    {
        var check = _validator.Check("  Peak   time  ", []);
        Assert.Equal(NewNameProblem.None, check.Problem);
        Assert.Equal("Peak time", check.Name);
    }

    [Theory]
    [InlineData("Warmup")]
    [InlineData("warmup")]
    [InlineData("  WARMUP ")]
    public void A_name_already_taken_is_refused_ignoring_case_and_edge_spaces(string raw)
    {
        var check = _validator.Check(raw, ["Peak time", "Warmup"]);
        Assert.Equal(NewNameProblem.Duplicate, check.Problem);
        Assert.Null(check.Name);
    }

    [Fact]
    public void A_name_of_the_longest_length_is_accepted_and_one_more_is_refused()
    {
        Assert.Equal(NewNameProblem.None, _validator.Check(new string('a', _validator.MaxLength), []).Problem);
        Assert.Equal(NewNameProblem.TooLong, _validator.Check(new string('a', _validator.MaxLength + 1), []).Problem);
    }

    [Fact]
    public void A_name_that_only_differs_from_a_taken_one_is_accepted()
    {
        Assert.Equal(NewNameProblem.None, _validator.Check("Warmup 2", ["Warmup"]).Problem);
    }
}
