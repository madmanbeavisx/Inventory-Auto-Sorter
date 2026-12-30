using InventoryAutoSorter.Core.Carry;
using InventoryAutoSorter.Core.Filters;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public sealed class CarryTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("sorter").FullName;
    string FilePath => Path.Combine(_dir, "sub", "pinned.json");
    public void Dispose() => Directory.Delete(_dir, true);

    static LeaveRules Rules(bool backpack = false, string own = "", params string[] kinds) => new(
        new FilterCompiler(Catalog, _ => null),
        CarriedKind.All.Where(k => kinds.Contains(k.Key)).Select(k => k.Filter).Append(own), backpack);

    [Fact] public void Nothing_is_left_on_the_player_unless_chosen() =>
        Assert.False(Rules().Leaves(Item("pills", "Medication"), inBackpack: false));

    [Theory]
    [InlineData("Meds", "Medication")] [InlineData("Meds", "Injectors")] [InlineData("Ammo", "Ammo")]
    [InlineData("Magazines", "Magazines")] [InlineData("Grenades", "Throwables")] [InlineData("Food and drink", "Provisions")]
    [InlineData("Keys", "Keys")] [InlineData("Money", "Money")]
    public void A_chosen_kind_stays_and_other_items_go(string kind, string category)
    {
        Assert.True(Rules(kinds: kind).Leaves(Item("x", category), false));
        Assert.False(Rules(kinds: kind).Leaves(Item("x", "Barter items"), false));
    }

    [Fact] public void Items_brought_into_the_raid_can_stay_while_loot_goes()
    {
        Assert.True(Rules(kinds: "Not found in raid").Leaves(Item("mine", "Barter items"), false));
        Assert.False(Rules(kinds: "Not found in raid").Leaves(Item("loot", "Barter items", fir: true), false));
    }

    [Fact] public void Every_kind_is_a_valid_filter() => Assert.All(CarriedKind.All, k => Assert.Empty(Compile(k.Filter).Errors));

    [Fact] public void Own_filter_works_beside_the_kinds()
    {
        var rules = Rules(own: "n:salewa", kinds: "Keys");
        Assert.True(rules.Leaves(Item("Salewa kit", "Medication"), false));
        Assert.True(rules.Leaves(Item("dorm key", "Keys"), false));
        Assert.False(rules.Leaves(Item("pills", "Medication"), false));
    }

    [Fact] public void The_backpack_is_emptied_unless_it_is_included()
    {
        Assert.False(Rules(kinds: "Meds").Leaves(Item("pills", "Medication"), inBackpack: true));
        Assert.True(Rules(backpack: true, kinds: "Meds").Leaves(Item("pills", "Medication"), inBackpack: true));
    }

    [Fact] public void A_mistake_in_the_own_filter_is_reported_and_takes_nothing_off_the_player()
    {
        var rules = Rules(own: "Medicatoin");
        Assert.NotEmpty(rules.Errors);
        Assert.True(rules.Leaves(Item("can", "Provisions"), false));
        Assert.False(rules.Leaves(Item("can", "Provisions"), inBackpack: true));
    }

    [Fact] public void Pins_are_there_next_time()
    {
        new PinnedItems(FilePath).Set("a", true);
        Assert.True(new PinnedItems(FilePath).Contains("a"));
        Assert.False(new PinnedItems(FilePath).Contains("b"));
    }

    [Fact] public void A_pin_can_be_removed()
    {
        var pins = new PinnedItems(FilePath);
        pins.Set("a", true);
        pins.Set("a", false);
        Assert.False(pins.Contains("a"));
        Assert.False(new PinnedItems(FilePath).Contains("a"));
    }

    [Fact] public void Only_the_oldest_pins_are_forgotten_when_there_are_too_many()
    {
        var pins = new PinnedItems(FilePath, most: 2);
        foreach (string id in new[] { "a", "b", "c" }) pins.Set(id, true);
        Assert.Equal([false, true, true], new[] { "a", "b", "c" }.Select(new PinnedItems(FilePath).Contains));
    }

    [Fact] public void A_damaged_pin_file_is_kept_and_reported()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, "[\"a");
        var pins = new PinnedItems(FilePath);
        Assert.NotNull(pins.LoadError);
        Assert.False(pins.Contains("a"));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(FilePath), "*.damaged-*"));
    }
}
