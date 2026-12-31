using InventoryAutoSorter.Core.Categories;
using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;

namespace InventoryAutoSorter.Core.Tests;

internal static class TestItems
{
    public static readonly CategoryCatalog Catalog = CategoryCatalog.English();

    /// <summary>An item filed under the named category and all its parents, as the handbook does.</summary>
    public static ItemFacts Item(string name, string category, string caliber = "", bool fir = false,
        bool quest = false, bool hideout = false, bool wishlist = false, double value = 0) => new()
    {
        Name = name, ShortName = name, TemplateId = name, Caliber = caliber, FoundInRaid = fir, NeededForQuest = quest,
        NeededForHideout = hideout, Wishlisted = wishlist, ValuePerSlot = value,
        CategoryIds = Catalog.WithParents(Catalog.Resolve(category).Single()),
    };

    public static CompiledFilter Compile(string expression, params Preset[] presets) =>
        new FilterCompiler(Catalog, n => presets.FirstOrDefault(p => p.Name.Equals(n, StringComparison.OrdinalIgnoreCase)))
            .Compile(FilterExpression.Parse(expression));

    public static bool Matches(string expression, ItemFacts item, params Preset[] presets) =>
        Compile(expression, presets).Match(item).IsMatch;
}
