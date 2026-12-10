using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace FlashlightOffhand.Client.Patches;

/// <summary>
/// After the arms are solved (end of Player.VisualPass), turn the light model so its beam points along the aim:
/// the barrel for Harries, the look direction (pitched down a little) for the side hold.
/// </summary>
public class BeamAimPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.VisualPass));

    [PatchPostfix]
    public static void Postfix(Player __instance)
    {
        try
        {
            var c = Plugin.Current;
            if (c == null || c.Player != __instance || !c.IsShown) return;

            Quaternion aim;
            if (c.IsHarries && __instance.HandsController is Player.FirearmController fc)
            {
                aim = Quaternion.LookRotation(fc.WeaponDirection);
            }
            else
            {
                aim = Quaternion.LookRotation(__instance.LookDirection);
                aim = Quaternion.AngleAxis(HoldOffsets.SidePitch, aim * Vector3.right) * aim;
            }
            Vector3 grip = c.Mode == HoldMode.Harries ? HoldOffsets.GripOffset.Value : c.Mode == HoldMode.HarriesLeft ? HoldOffsets.LeftGrip.Value : HoldOffsets.SideGrip.Value;
            c.Palm.Aim(aim, grip, c.HoldBone);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Beam aim failed: {e.Message}");
        }
    }
}
