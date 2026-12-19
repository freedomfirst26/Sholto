namespace Sholto.Data.Tests;

/// <summary>The tour's bus messages have the shapes the App store and the MainUI tour rely on.</summary>
public class TutorialMessagesTests
{
    [Fact]
    public void Startup_settled_is_a_singleton_state_event()
    {
        var settled = new StartupSettled();

        Assert.Equal(0, settled.Slot);
        Assert.IsAssignableFrom<IStateEvent>(settled);
    }

    [Fact]
    public void Get_tutorial_progress_answers_a_task_of_progress()
    {
        Assert.True(typeof(IQuery<Task<TutorialProgress>>).IsAssignableFrom(typeof(GetTutorialProgress)));
    }
}
