namespace InventoryAutoSorter.Core.Presets;

/// <summary>The presets everyone starts with.</summary>
public static class BuiltInPresets
{
    public static readonly IReadOnlyList<Preset> All =
    [
        new("Meds", "Medication"),
        new("Stims", "Injectors"),
        new("Ammo", "Ammo"),
        new("Food and drink", "Provisions"),
        new("Weapons", "Weapons|!Throwables"),
        new("Grenades", "Throwables"),
        new("Magazines", "Magazines"),
        new("Weapon parts", "Weapon parts & mods|!Magazines"),
        new("Armor", "Body armor|Armored rigs|Armor plates"),
        new("Gear", "Gear|!Storage containers|!Secure containers"),
        new("Keys", "Keys"),
        new("Info items", "Info items"),
        new("Barter", "Barter items"),
        new("Valuable barter", "Barter items|value>20000"),
        new("Cheap barter", "Barter items|value<8000"),
        new("Quest items", "quest"),
        new("Hideout items", "hideout"),
        new("Wishlist", "wishlist"),
        new("Found in raid", "fir"),
        new("Money", "Money"),
        new("Everything else", "all"),
    ];
}
