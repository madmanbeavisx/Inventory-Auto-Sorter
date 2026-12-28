using InventoryAutoSorter.Core.Native;

namespace InventoryAutoSorter.Core.Tests;

public class TagLengthCheckTests
{
    // test rbp,rbp / je +A7 / cmp dword [rbp+10h],16 / jle +9D / mov rcx,...
    static readonly byte[] Game = [0x48, 0x85, 0xED, 0x0F, 0x84, 0xA7, 0, 0, 0, 0x83, 0x7D, 0x10, 0x10, 0x0F, 0x8E, 0x9D, 0, 0, 0, 0x48, 0x8B, 0x0D];

    [Fact] public void Finds_the_jump_after_the_length_comparison() => Assert.Equal(13, TagLengthCheck.FindJump(Game));

    [Fact] public void Always_jumping_keeps_the_size_and_the_destination()
    {
        var code = Game.ToArray();
        TagLengthCheck.AlwaysPass.CopyTo(code.AsSpan(TagLengthCheck.FindJump(code)));
        Assert.Equal([0x90, 0xE9, 0x9D, 0, 0, 0], code[13..19]);
        Assert.Equal(Game[..13], code[..13]);
        Assert.Equal(Game[19..], code[19..]);
    }

    [Fact] public void Unknown_code_is_not_touched() => Assert.Equal(-1, TagLengthCheck.FindJump([0x48, 0x85, 0xED, 0x83, 0x7D, 0x10, 0x20, 0x0F, 0x8E, 0, 0, 0, 0]));

    [Fact] public void Two_candidates_are_ambiguous() => Assert.Equal(-1, TagLengthCheck.FindJump([.. Game, .. Game]));
}
