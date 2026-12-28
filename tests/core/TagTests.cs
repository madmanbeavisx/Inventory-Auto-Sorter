using InventoryAutoSorter.Core.Filters;

namespace InventoryAutoSorter.Core.Tests;

public class TagTests
{
    [Fact] public void Plain_text_is_not_a_sorting_tag() => Assert.False(ContainerTag.Parse("My meds").IsOrganizer);
    [Fact] public void Filter_is_read_from_among_other_text() =>
        Assert.Equal("Medication|fir", ContainerTag.Parse("Meds @o Medication|fir; @sl").Filter.ToString());
    [Fact] public void Bare_tag_accepts_everything() => Assert.Equal("all", ContainerTag.Parse("Junk @o").Filter.ToString());
    [Fact] public void Closing_semicolon_is_optional() => Assert.Equal("Food", ContainerTag.Parse("@o Food").Filter.ToString());
    [Fact] public void Several_tags_are_alternatives() =>
        Assert.Equal("Food; Drinks", ContainerTag.Parse("@o Food; @o Drinks;").Filter.ToString());
    [Fact] public void Bare_tag_next_to_a_lock_stays_bare()
    {
        var t = ContainerTag.Parse("@o @sl");
        Assert.Equal("all", t.Filter.ToString());
        Assert.True(t.SortLocked);
    }
    [Fact] public void Move_lock_also_locks_sorting() => Assert.True(ContainerTag.Parse("Keys @ml").SortLocked);
    [Fact] public void Lock_must_be_a_separate_word() => Assert.False(ContainerTag.Parse("me@slack").SortLocked);
    [Fact] public void Order_is_read() => Assert.Equal(2, ContainerTag.Parse("@o Food|#:2;").Filter.Order);
    [Fact] public void Null_is_an_empty_tag() => Assert.False(ContainerTag.Parse(null).IsOrganizer);

    [Theory]
    [InlineData("Meds", "Meds @o p:X;")] [InlineData("", "@o p:X;")]
    [InlineData("Meds @o Food; @sl", "Meds @sl @o p:X;")] [InlineData("@o A; @o B;", "@o p:X;")]
    public void Setting_a_filter_keeps_the_rest_of_the_tag(string before, string after) =>
        Assert.Equal(after, ContainerTag.SetFilter(before, "p:X"));
    [Fact] public void Setting_several_rules_writes_several_tags() =>
        Assert.Equal("@o Food; @o Drinks;", ContainerTag.SetFilter("", "Food; Drinks"));
    [Fact] public void Clearing_removes_only_the_filter() => Assert.Equal("Meds @sl", ContainerTag.SetFilter("Meds @o Food; @sl", ""));
    [Theory]
    [InlineData("Meds @o Food;", "@ml", "Meds @ml @o Food;")] [InlineData("Meds @sl", "@ml", "Meds @ml")]
    [InlineData("Meds @ml @o Food;", "", "Meds @o Food;")]
    public void Setting_a_lock_replaces_the_old_one(string before, string word, string after) =>
        Assert.Equal(after, ContainerTag.SetLock(before, word));
}
