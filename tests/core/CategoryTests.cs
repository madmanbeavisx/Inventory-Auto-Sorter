using InventoryAutoSorter.Core.Categories;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public class CategoryTests
{
    [Fact] public void Every_category_has_a_term_that_finds_only_itself() =>
        Assert.All(Catalog.All, c => Assert.Equal(c.Id, Assert.Single(Catalog.Resolve(Catalog.TermFor(c.Id)))));
    [Fact] public void Every_category_works_when_written_in_a_filter() =>
        Assert.All(Catalog.All, c => Assert.True(Matches(Catalog.TermFor(c.Id), new() { CategoryIds = Catalog.WithParents(c.Id) }), c.Name));
    [Fact] public void Shared_name_finds_all_of_them() => Assert.Equal(2, Catalog.Resolve("Factory").Count);
    [Fact] public void Part_of_a_name_is_enough() => Assert.NotEmpty(Catalog.Resolve("figurines"));
    [Fact] public void Exact_name_wins_over_partial() => Assert.Single(Catalog.Resolve("Ammo"));
    [Fact] public void Local_names_and_modded_categories_can_be_added()
    {
        var pills = Catalog.Resolve("Pills").Single();
        var c = Catalog.With([new Category(pills, "", "Tabletten"), new Category("mod1", "", "Drones")]);
        Assert.Equal(pills, Assert.Single(c.Resolve("Tabletten")));
        Assert.Equal(pills, Assert.Single(c.Resolve("Pills")));
        Assert.Equal("mod1", Assert.Single(c.Resolve("Drones")));
    }
    // The game drops "×" from a tag when it is saved.
    [Fact] public void Terms_are_written_without_the_multiplication_sign() =>
        Assert.All(Catalog.All, c => Assert.DoesNotContain('×', Catalog.TermFor(c.Id)));
    [Fact] public void A_term_that_lost_its_multiplication_sign_still_finds_only_its_category() =>
        Assert.All(Catalog.All.Where(c => c.Name.Contains('×')), c =>
            Assert.Equal(c.Id, Assert.Single(Catalog.Resolve(c.Name.Replace("×", "")))));
    [Theory]
    [InlineData("9x19mm")] [InlineData("9X19MM")] [InlineData("9×19mm")] [InlineData("919mm")] [InlineData("9x19")] [InlineData("Rounds>919mm")]
    public void Ammo_category_can_be_written_in_several_ways(string typed) =>
        Assert.Equal("9×19mm", Catalog.All.Single(c => c.Id == Assert.Single(Catalog.Resolve(typed))).Name);
    [Theory]
    [InlineData("919mm", "9x19mm")] [InlineData("9×19mm", "9x19mm")] [InlineData("Factory", "Factory")] [InlineData("Nonsense", "Nonsense")]
    public void Old_spelling_is_rewritten_when_it_means_one_category(string typed, string written) =>
        Assert.Equal(written, Catalog.Canonical(typed));
}
