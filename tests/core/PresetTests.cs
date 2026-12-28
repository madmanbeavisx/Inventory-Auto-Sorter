using InventoryAutoSorter.Core.Presets;
using static InventoryAutoSorter.Core.Tests.TestItems;

namespace InventoryAutoSorter.Core.Tests;

public sealed class PresetTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("sorter").FullName;
    string FilePath => Path.Combine(_dir, "sub", "presets.json");
    PresetLibrary Open() => new(new JsonPresetStore(FilePath));
    public void Dispose() => Directory.Delete(_dir, true);

    [Fact] public void Every_built_in_preset_is_a_valid_filter() =>
        Assert.All(BuiltInPresets.All, p => Assert.Empty(Compile(p.Filter, [.. BuiltInPresets.All]).Errors));
    [Fact] public void Saved_preset_is_there_next_time()
    {
        Assert.Null(Open().Save(new Preset("My meds", "Medication|fir")));
        Assert.Equal("Medication|fir", Open().Find("my MEDS").Filter);
    }
    [Fact] public void Player_version_replaces_a_built_in_one()
    {
        var lib = Open();
        lib.Save(new Preset("Meds", "Pills"));
        Assert.Equal("Pills", lib.Find("Meds").Filter);
        Assert.Single(lib.All, p => p.Name == "Meds");
    }
    [Fact] public void Deleting_a_replacement_brings_the_built_in_one_back()
    {
        var lib = Open();
        lib.Save(new Preset("Meds", "Pills"));
        lib.Delete("Meds");
        Assert.Equal(BuiltInPresets.All.Single(p => p.Name == "Meds").Filter, Open().Find("Meds").Filter);
    }
    [Theory]
    [InlineData("")] [InlineData("  ")] [InlineData("a|b")] [InlineData("a;b")] [InlineData("a@b")] [InlineData("a=b")]
    public void Name_that_would_break_a_tag_is_refused(string name) => Assert.NotNull(Open().Save(new Preset(name, "Food")));
    [Fact] public void Empty_filter_is_refused() => Assert.NotNull(Open().Save(new Preset("X", " ")));
    [Fact] public void Damaged_file_is_kept_and_reported()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, "{ not json");
        var lib = Open();
        Assert.NotNull(lib.LoadError);
        lib.Save(new Preset("New", "Food"));
        Assert.Contains(Directory.GetFiles(Path.GetDirectoryName(FilePath)), f => File.ReadAllText(f) == "{ not json");
    }
    [Fact] public void Shared_text_can_be_imported()
    {
        var p = new Preset("Quest barter", "Barter items|quest; n:bolts");
        Assert.Equal(p, PresetText.Import("  " + PresetText.Export(p) + "\r\n"));
    }
    [Theory]
    [InlineData("hello")] [InlineData("")] [InlineData("= Food")] [InlineData("X =")] [InlineData(null)]
    public void Other_text_is_not_imported(string text) => Assert.Null(PresetText.Import(text));
}
