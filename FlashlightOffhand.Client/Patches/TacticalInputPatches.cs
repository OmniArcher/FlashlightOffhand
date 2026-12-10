using System.Reflection;
using EFT;
using EFT.InputSystem;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace FlashlightOffhand.Client.Patches;

internal static class TacticalInput
{
    /// <summary>Handles T and the mode key for the offhand light. Returns true when handled (skip the vanilla code).</summary>
    public static bool Handle(ECommand command)
    {
        var c = Plugin.Current;
        if (c == null || !c.IsShown) return false;
        switch (command)
        {
            case ECommand.ToggleTacticalDevice: return c.Toggle();
            case ECommand.NextTacticalDevice: return c.NextMode();
            default: return false; // ReleaseTactical is ignored: T always toggles.
        }
    }
}

/// <summary>Empty hands translator ignores the tactical commands in vanilla.</summary>
public class OffhandInputPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(EmptyHandsInputTranslator), nameof(EmptyHandsInputTranslator.TranslateCommand));

    [PatchPrefix]
    public static bool Prefix(ECommand command, ref InputNode.ETranslateResult __result)
    {
        if (!TacticalInput.Handle(command)) return true;
        __result = InputNode.ETranslateResult.Block;
        return false;
    }
}

/// <summary>Knife translator ignores the tactical commands in vanilla.</summary>
public class KnifeInputPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(KnifeInputTranslator), nameof(KnifeInputTranslator.TranslateCommand));

    [PatchPrefix]
    public static bool Prefix(ECommand command, ref InputNode.ETranslateResult __result)
    {
        if (!TacticalInput.Handle(command)) return true;
        __result = InputNode.ETranslateResult.Block;
        return false;
    }
}

/// <summary>Pistol translator: take over only when the offhand light is shown (the weapon has no light then).</summary>
public class FirearmInputPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.TranslateCommand));

    [PatchPrefix]
    public static bool Prefix(ECommand command, ref InputNode.ETranslateResult __result)
    {
        if (!TacticalInput.Handle(command)) return true;
        __result = InputNode.ETranslateResult.Block;
        return false;
    }
}
