using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;

namespace InventoryAutoSorter.Core.Tests;

public class RuleDraftTests
{
    static FilterDraft Draft(string text) => new(text);

    [Fact] public void Clicking_goes_from_off_to_wanted_to_excluded_to_off()
    {
        var d = Draft("");
        var seen = new List<Choice>();
        for (int i = 0; i < 3; i++) { d.Current.Cycle(TermKind.Category, "Food"); seen.Add(d.Current.StateOf(TermKind.Category, "Food")); }
        Assert.Equal([Choice.Wanted, Choice.Excluded, Choice.Off], seen);
    }
    [Fact] public void Existing_filter_can_be_opened_and_changed()
    {
        var d = Draft("Food|fir");
        d.Current.Cycle(TermKind.FoundInRaid);
        d.Current.Cycle(TermKind.Category, "Drinks");
        Assert.Equal("Food|!fir|Drinks", d.ToString());
    }
    [Fact] public void Limit_is_replaced_not_added()
    {
        var d = Draft("value>100");
        d.Current.SetText(TermKind.MinValue, "20k");
        Assert.Equal("value>20000", d.ToString());
    }
    [Fact] public void Blank_limit_removes_it()
    {
        var d = Draft("Food|value>100");
        d.Current.SetText(TermKind.MinValue, "");
        Assert.Equal("Food", d.ToString());
    }
    [Fact] public void Half_typed_limit_is_kept_out_of_the_filter()
    {
        var d = Draft("Food");
        Assert.False(d.Current.SetText(TermKind.MinValue, "abc"));
        Assert.Equal("Food", d.ToString());
    }
    [Fact] public void Second_rule_is_an_alternative()
    {
        var d = Draft("Food");
        d.AddRule();
        d.Current.Cycle(TermKind.Name, "bolts");
        Assert.Equal("Food; n:bolts", d.ToString());
    }
    [Fact] public void Empty_rules_are_left_out() { var d = Draft("Food"); d.AddRule(); Assert.Equal("Food", d.ToString()); }
    [Fact] public void Last_rule_can_be_removed_and_leaves_a_blank_one()
    {
        var d = Draft("Food");
        d.RemoveCurrent();
        Assert.Equal("", d.ToString());
        Assert.NotNull(d.Current);
    }
    [Fact] public void Separators_typed_into_a_name_cannot_break_the_filter()
    {
        var d = Draft("");
        d.Current.Cycle(TermKind.Name, "a|b;@o");
        Assert.Single(FilterExpression.Parse(d.ToString()).Rules);
        Assert.Single(FilterExpression.Parse(d.ToString()).Rules[0]);
    }
    [Fact] public void Exclamation_mark_typed_into_a_name_does_not_exclude_it()
    {
        var d = Draft("");
        d.Current.Cycle(TermKind.Name, "!bolts");
        Assert.Equal("n:bolts", d.ToString());
    }
    [Fact] public void Builder_shows_a_damaged_ammo_category_as_chosen()
    {
        var draft = new FilterDraft("919mm|9×19mm|!Factory|n:919mm", TestItems.Catalog.Canonical);
        Assert.Equal(Choice.Wanted, draft.Current.StateOf(TermKind.Category, "9x19mm"));
        Assert.Equal("9x19mm|!Factory|n:919mm", draft.ToString());
    }
}
