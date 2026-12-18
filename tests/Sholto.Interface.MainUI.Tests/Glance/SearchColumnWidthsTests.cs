using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>The search table's column width model: limits, saving and restoring, reset.</summary>
public class SearchColumnWidthsTests
{
    [Fact]
    public void A_new_model_starts_at_the_default_widths()
    {
        var widths = new SearchColumnWidths(new MemorySearchColumnStore());

        Assert.Equal(220, widths.WidthOf(SearchColumn.Artist));
        Assert.Equal(92, widths.WidthOf(SearchColumn.Rating));
    }

    [Fact]
    public void A_width_is_held_between_its_minimum_and_maximum()
    {
        var widths = new SearchColumnWidths(new MemorySearchColumnStore());

        Assert.Equal(widths.MinOf(SearchColumn.Rating), widths.Set(SearchColumn.Rating, 5));
        Assert.Equal(600, widths.Set(SearchColumn.Artist, 5000));
        Assert.Equal(300, widths.Set(SearchColumn.Genre, 300));
    }

    [Fact]
    public void Setting_a_width_tells_listeners_but_does_not_save_until_commit()
    {
        var store = new MemorySearchColumnStore();
        var widths = new SearchColumnWidths(store);
        var changed = 0;
        widths.Changed += () => changed++;

        widths.Set(SearchColumn.Key, 100);

        Assert.Equal(1, changed);
        Assert.Equal(0, store.Saves);
        widths.Commit();
        Assert.Equal(1, store.Saves);
    }

    [Fact]
    public void Committed_widths_come_back_in_a_new_model()
    {
        var store = new MemorySearchColumnStore();
        var first = new SearchColumnWidths(store);
        first.Set(SearchColumn.Artist, 333);
        first.Set(SearchColumn.Time, 77);
        first.Commit();

        var second = new SearchColumnWidths(store);

        Assert.Equal(333, second.WidthOf(SearchColumn.Artist));
        Assert.Equal(77, second.WidthOf(SearchColumn.Time));
        Assert.Equal(130, second.WidthOf(SearchColumn.Genre));
    }

    [Fact]
    public void Reset_puts_one_column_back_and_saves()
    {
        var store = new MemorySearchColumnStore();
        var widths = new SearchColumnWidths(store);
        widths.Set(SearchColumn.Artist, 400);
        widths.Set(SearchColumn.Genre, 200);

        widths.Reset(SearchColumn.Artist);

        Assert.Equal(220, widths.WidthOf(SearchColumn.Artist));
        Assert.Equal(200, widths.WidthOf(SearchColumn.Genre));
        Assert.Equal(1, store.Saves);
        Assert.Equal(220, new SearchColumnWidths(store).WidthOf(SearchColumn.Artist));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{\"Artist\":\"wide\"}")]
    [InlineData("{\"Nope\":50}")]
    public void Unusable_saved_text_leaves_the_defaults(string saved)
    {
        var widths = new SearchColumnWidths(new MemorySearchColumnStore(saved));

        Assert.Equal(220, widths.WidthOf(SearchColumn.Artist));
    }

    [Fact]
    public void A_saved_width_outside_the_limits_is_pulled_back_in()
    {
        var widths = new SearchColumnWidths(new MemorySearchColumnStore("{\"Artist\":1}"));

        Assert.Equal(widths.MinOf(SearchColumn.Artist), widths.WidthOf(SearchColumn.Artist));
    }
}
