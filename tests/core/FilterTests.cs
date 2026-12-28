using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public class FilterTests
{
    static readonly ItemFacts Salewa = Item("Salewa first aid kit", "Medkits", value: 9000);
    static readonly ItemFacts Propital = Item("Propital injector", "Injectors", fir: true);
    static readonly ItemFacts Gpu = Item("Graphics card", "Electronics", fir: true, hideout: true, value: 300000);
    static readonly ItemFacts Bolts = Item("Bolts", "Building materials", value: 12000);
    static readonly ItemFacts Bt = Item("5.45x39mm BT gs", "Rounds", caliber: "Caliber545x39");

    [Fact] public void Category_includes_its_subcategories() => Assert.True(Matches("Medication", Salewa));
    [Fact] public void Subcategory_excludes_its_siblings() => Assert.False(Matches("Injectors", Salewa));
    [Theory]
    [InlineData("Medical")] [InlineData("medication")] [InlineData("Stimulants")] [InlineData("stims")]
    public void Friendly_category_names_work(string term) => Assert.True(Matches(term, Propital));

    [Fact] public void Terms_of_one_kind_are_alternatives() => Assert.True(Matches("Medication|Electronics", Gpu));
    [Fact] public void Different_kinds_must_all_match() => Assert.False(Matches("Medication|fir", Salewa));
    [Fact] public void Both_kinds_matching_is_a_match() => Assert.True(Matches("Medication|fir", Propital));
    [Fact] public void Separate_rules_are_alternatives() => Assert.True(Matches("Medication|fir; n:bolts", Bolts));

    [Fact] public void Excluded_name_is_rejected() => Assert.False(Matches("Barter|!n:graphics", Gpu));
    [Fact] public void Excluded_name_in_the_older_spelling_is_rejected() => Assert.False(Matches("Barter|n:!graphics", Gpu));
    [Fact] public void Only_exclusions_accepts_everything_else() => Assert.True(Matches("!Weapons", Gpu));
    [Fact] public void Excluded_category_is_rejected() => Assert.False(Matches("Barter|!Electronics", Gpu));

    [Theory]
    [InlineData("cal:5.45x39")] [InlineData("cal:545x39")] [InlineData("cal:Caliber545x39")]
    public void Caliber_can_be_written_with_or_without_dots(string term) => Assert.True(Matches(term, Bt));
    [Theory]
    [InlineData("9x19", "Caliber9x19PARA", true)] [InlineData("7.62x54", "Caliber762x54R", true)]
    [InlineData(".45 ACP", "Caliber1143x23ACP", true)] [InlineData(".300 BLK", "Caliber762x35", true)]
    [InlineData("12/70", "Caliber12g", true)] [InlineData("12", "Caliber127x55", false)]
    [InlineData("7.62x5", "Caliber762x51", false)]
    public void Common_caliber_names_match_the_right_ammo(string typed, string caliber, bool expected) =>
        Assert.Equal(expected, Matches("cal:" + typed, Item("round", "Rounds", caliber: caliber)));

    [Fact] public void Not_fir_rejects_found_in_raid() => Assert.False(Matches("not-fir", Propital));
    [Fact] public void Older_fir_spelling_works() => Assert.True(Matches("--fir", Propital));
    [Fact] public void Needs_are_alternatives() => Assert.True(Matches("quest|hideout", Gpu));
    [Fact] public void Wishlist_need_is_checked() => Assert.False(Matches("wishlist", Gpu));

    [Fact] public void Value_above_the_limit_matches() => Assert.True(Matches("value>20k", Gpu));
    [Fact] public void Value_equal_to_the_limit_does_not() => Assert.False(Matches("value>12000", Bolts));
    [Fact] public void Value_range_needs_both_ends() => Assert.False(Matches("value>10k|value<100k", Gpu));

    [Fact] public void Preset_is_looked_up_by_name() =>
        Assert.True(Matches("p:My meds", Salewa, new Preset("My Meds", "Medkits")));
    [Fact] public void Preset_can_be_narrowed() =>
        Assert.False(Matches("p:My meds|fir", Salewa, new Preset("My Meds", "Medkits")));
    [Fact] public void Missing_preset_is_reported_and_matches_nothing()
    {
        var f = Compile("p:Gone");
        Assert.Contains("Gone", Assert.Single(f.Errors));
        Assert.False(f.Match(Salewa).IsMatch);
    }
    [Fact] public void Presets_that_refer_to_each_other_are_reported() =>
        Assert.NotEmpty(Compile("p:A", new Preset("A", "p:B"), new Preset("B", "p:A")).Errors);

    [Fact] public void Unknown_category_is_reported_and_matches_nothing()
    {
        var f = Compile("Medcal");
        Assert.Contains("Medcal", Assert.Single(f.Errors));
        Assert.False(f.Match(Salewa).IsMatch);
    }
    [Fact] public void Unknown_exclusion_does_not_let_everything_in() => Assert.False(Matches("!Medcal", Salewa));
    [Theory]
    [InlineData("value>lots")] [InlineData("n:")] [InlineData("cal:")] [InlineData("#:first")]
    public void Malformed_terms_are_reported(string term) => Assert.NotEmpty(Compile(term).Errors);
    [Fact] public void Malformed_term_does_not_widen_the_filter() => Assert.False(Matches("Medication|value>lots", Salewa));

    [Theory]
    [InlineData("Medication|fir")] [InlineData("Barter items|!n:GPU")] [InlineData("cal:5.45x39|value>20000|value<90000")]
    [InlineData("quest|hideout; wishlist")] [InlineData("p:Meds|!fir")] [InlineData("#:2|all")]
    public void Text_survives_a_round_trip(string text) => Assert.Equal(text, FilterExpression.Parse(text).ToString());

    [Theory]
    [InlineData("cal:5.45x39", "Ammo")] [InlineData("Injectors", "Medication")]
    [InlineData("Medication|fir", "Medication")] [InlineData("Medication", "all")] [InlineData("n:propital", "Injectors")]
    public void Narrower_filter_is_more_specific(string narrow, string broad)
    {
        var item = Item("Propital 5.45", narrow.StartsWith("cal") ? "Rounds" : "Injectors", caliber: "Caliber545x39", fir: true);
        Assert.True(Compile(narrow).Match(item).Specificity > Compile(broad).Match(item).Specificity);
    }
}
