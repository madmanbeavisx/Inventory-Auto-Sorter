namespace InventoryAutoSorter.Core.Filters;

/// <summary>What filters may ask about an item. The client fills this in from the game.</summary>
public sealed record ItemFacts
{
    /// <summary>The same for all items of one kind.</summary>
    public string TemplateId { get; init; } = "";
    public string Name { get; init; } = "";
    public string ShortName { get; init; } = "";
    /// <summary>The item's handbook category and all categories above it.</summary>
    public IReadOnlySet<string> CategoryIds { get; init; } = new HashSet<string>();
    /// <summary>The game's caliber name, for rounds and ammo packs only.</summary>
    public string Caliber { get; init; } = "";
    public bool FoundInRaid { get; init; }
    public bool NeededForQuest { get; init; }
    public bool NeededForHideout { get; init; }
    public bool Wishlisted { get; init; }
    public double ValuePerSlot { get; init; }
}
