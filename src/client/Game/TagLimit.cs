using System;
using System.Runtime.InteropServices;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Common;
using InventoryAutoSorter.Core.Native;

namespace InventoryAutoSorter.Game;

/// <summary>
/// SPT 5.0's game refuses tags over 16 characters when they are saved, which is too short for most
/// filters. This switches that check off in memory; the game's files are not changed. The server has no limit.
/// </summary>
internal static class TagLimit
{
    const int Raised = 500, MethodBytes = 0x180;
    const uint ExecuteReadWrite = 0x40;

    /// <summary>The longest tag that can be saved now.</summary>
    public static int Current { get; private set; } = TagLengthCheck.GameLimit;

    public static unsafe void Raise()
    {
        var set = AccessTools.Method(typeof(TagComponent), nameof(TagComponent.Set));
        var info = (IntPtr)Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(set).GetValue(null);
        byte* code = *(byte**)info;

        int at = TagLengthCheck.FindJump(new ReadOnlySpan<byte>(code, MethodBytes));
        if (at < 0)
        {
            Plugin.Log.LogWarning($"This game version checks tags differently, so tags stay limited to {Current} characters.");
            return;
        }
        var patch = TagLengthCheck.AlwaysPass;
        if (!VirtualProtect(code + at, (nuint)patch.Length, ExecuteReadWrite, out uint before))
        {
            Plugin.Log.LogWarning($"The tag limit could not be raised (error {Marshal.GetLastWin32Error()}), so tags stay limited to {Current} characters.");
            return;
        }
        patch.CopyTo(new Span<byte>(code + at, patch.Length));
        VirtualProtect(code + at, (nuint)patch.Length, before, out _);
        FlushInstructionCache(GetCurrentProcess(), code + at, (nuint)patch.Length);
        Current = Raised;
        Plugin.Log.LogInfo($"Tags can now have {Raised} characters.");
    }

    [DllImport("kernel32", SetLastError = true)]
    static extern unsafe bool VirtualProtect(void* address, nuint size, uint protection, out uint before);
    [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32")] static extern unsafe bool FlushInstructionCache(IntPtr process, void* address, nuint size);
}
