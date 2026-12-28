using InventoryAutoSorter.Core.Filters;
using InventoryAutoSorter.Core.Presets;

namespace InventoryAutoSorter.Core.Tests;

public class PresetTagLengthTests
{
    [Fact] public void Presets_with_spaces_survive_a_round_trip_through_the_tag() => Assert.All(BuiltInPresets.All, p =>
    {
        string use = new Term(TermKind.Preset, p.Name).ToString();
        Assert.Equal(use, ContainerTag.Parse(ContainerTag.SetFilter("", use)).Filter.ToString());
    });
}
