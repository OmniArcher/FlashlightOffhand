using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace FlashlightOffhand.Client.Patches;

/// <summary>Pistol with the offhand light shown: lower the weapon's total ergonomics by the F12 percentage.</summary>
public class ErgonomicsPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.TotalErgonomicsFunc));

    [PatchPostfix]
    public static void Postfix(Player.FirearmController __instance, ref float __result)
    {
        var c = Plugin.Current;
        if (c == null || !c.PenaltyActive || !ReferenceEquals(c.Player.HandsController, __instance)) return;
        __result *= 1f - Plugin.ErgoPenalty.Value / 100f;
    }
}
