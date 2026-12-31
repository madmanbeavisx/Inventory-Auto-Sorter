using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.HandBook;
using EFT.InventoryLogic;
using EFT.UI;
using InventoryAutoSorter.Core.Categories;
using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;
using SPTushonka.Reflection.Il2Cpp;

namespace InventoryAutoSorter.Game;

/// <summary>Describes items to the filters. Quest and hideout needs are read once, when this is made.</summary>
internal sealed class GameFacts
{
    readonly HandbookIndex _handbook;
    readonly WishlistManager _wishlist;
    readonly Needs _quests, _hideout;
    readonly HashSet<string> _notLoaded = [];

    public GameFacts(ItemUiContext context)
    {
        _handbook = HandbookIndex.For(context.Handbook);
        _wishlist = context.WishlistManager;
        if (_wishlist == null) _notLoaded.Add(Term.Wishlist);
        _quests = Read(Term.Quest, () => Needs.OfQuests(context));
        _hideout = Read(Term.Hideout, Needs.OfHideout);
    }

    public CategoryCatalog Categories => _handbook.Categories;

    public FilterCompiler CompilerFor(PresetLibrary presets) => new(Categories, presets.Find, _notLoaded);

    public ItemFacts Describe(Item item)
    {
        string template = item.StringTemplateId;
        bool raid = item.SpawnedInSession;
        return new ItemFacts
        {
            TemplateId = template,
            Name = LocalizationExtensions.LocalizedName(item) ?? "",
            ShortName = LocalizationExtensions.LocalizedShortName(item) ?? "",
            CategoryIds = _handbook.CategoriesOf(template),
            Caliber = CaliberOf(item),
            FoundInRaid = raid,
            NeededForQuest = _quests.Includes(template, raid),
            NeededForHideout = _hideout.Includes(template, raid),
            Wishlisted = _wishlist != null && _wishlist.IsInWishlist(item.TemplateId, false, out _),
            ValuePerSlot = ValueOf(item) / Math.Max(1, Cells(item)),
        };
    }

    public static int Cells(Item item)
    {
        var size = item.CalculateCellSize();
        return size.X * size.Y;
    }

    /// <summary>Handbook price. Parts of a weapon or armor count, the contents of a container do not.</summary>
    double ValueOf(Item item)
    {
        if (item.IsContainer || item.TryCast<CompoundItem>() == null) return _handbook.PriceOf(item.StringTemplateId) * item.StackObjectsCount;
        return Il2CppConversions.ToManagedList(ItemExtensions.GetAllItems(item))
            .Sum(i => _handbook.PriceOf(i.StringTemplateId) * i.StackObjectsCount);
    }

    static string CaliberOf(Item item)
    {
        if (item.TryCast<Ammo>() is { } round) return round.Caliber ?? "";
        return item.TryCast<AmmoBox>()?.Cartridges?.Last?.TryCast<Ammo>()?.Caliber ?? "";
    }

    /// <summary>
    /// Needs that could not be read are remembered as not loaded. Treating them as "needs nothing" would
    /// clear out every container that collects them.
    /// </summary>
    Needs Read(string need, Func<Needs> read)
    {
        Needs needs = null;
        try { needs = read(); }
        catch (Exception e) { Plugin.Log.LogWarning($"The items for \"{need}\" could not be read: {e.Message}"); }
        if (needs == null) _notLoaded.Add(need);
        return needs ?? new Needs();
    }
}

/// <summary>The game's handbook as plain dictionaries, read once per handbook.</summary>
internal sealed class HandbookIndex
{
    static HandbookIndex _current;
    static IntPtr _source;

    readonly Dictionary<string, (string Category, double Price)> _items = [];
    readonly Dictionary<string, IReadOnlySet<string>> _paths = [];

    public CategoryCatalog Categories { get; }

    public static HandbookIndex For(Handbook handbook)
    {
        if (_current == null || _source != handbook.Pointer) (_current, _source) = (new HandbookIndex(handbook), handbook.Pointer);
        return _current;
    }

    HandbookIndex(Handbook handbook)
    {
        foreach (var item in handbook.Items) _items[item.Id] = (item.ParentId, item.Price);
        // Without it no item would match its container and all of them would be taken out.
        if (_items.Count == 0) throw new InvalidOperationException("The game's handbook is empty.");
        Categories = CategoryCatalog.English().With(handbook.Categories.Select(c => new Category(c.Id, c.ParentId, NameOf(c.Id))));
    }

    public double PriceOf(string template) => _items.TryGetValue(template, out var i) ? i.Price : 0;

    public IReadOnlySet<string> CategoriesOf(string template)
    {
        string category = _items.TryGetValue(template, out var i) ? i.Category ?? "" : "";
        if (!_paths.TryGetValue(category, out var path)) _paths[category] = path = Categories.WithParents(category);
        return path;
    }

    static string NameOf(string id)
    {
        string name = LocalizationExtensions.Localized(id, (string)null);
        return name == id ? "" : name;
    }
}
