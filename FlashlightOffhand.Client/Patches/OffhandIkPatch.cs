using System;
using System.Reflection;
using EFT;
using HarmonyLib;
using RootMotion.FinalIK;
using SPT.Reflection.Patching;
using UnityEngine;

namespace FlashlightOffhand.Client.Patches;

/// <summary>
/// Moves the left hand (limb IK 0) to the hold pose. Runs right after the game sets the IK targets (Player.IkProcess)
/// and before the solver runs (IkApply).
/// Harries: the game already weights this hand to the pistol grip (0 during reloads), so we only move the target.
/// Side: the animation owns the hand, so we force the IK weight ourselves.
/// The elbow is pointed at a goal point; the game's own bend (animation) is faded out while our pose is on.
/// </summary>
public class OffhandIkPatch : ModulePatch
{
    private static readonly AccessTools.FieldRef<Player, LimbIK[]> Limbs = AccessTools.FieldRefAccess<Player, LimbIK[]>("_limbs");

    private static IKSolverLimb _savedSolver;
    private static float _savedBendWeight;
    private static Vector3 _savedBendNormal;

    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.IkProcess));

    [PatchPostfix]
    public static void Postfix(Player __instance)
    {
        try
        {
            var c = Plugin.Current;
            bool active = c != null && c.Player == __instance && c.Mode != HoldMode.None && c.Blend > 0f;
            if (!active)
            {
                ElbowPlayer = null;
                RestoreBend();
                return;
            }
            // HarriesLeft (shoulder swap): the pistol is in the left hand, so the right hand (limb 1) holds the light.
            bool left = c.Mode == HoldMode.HarriesLeft;
            int limb = left ? 1 : 0;
            LimbIK[] limbs = Limbs(__instance);
            if (limbs == null || limbs.Length < 2 || limbs[limb] == null) return;
            var solver = limbs[limb].solver;

            bool harries = c.IsHarries;
            if (c.Mode == HoldMode.Harries && solver.IKPositionWeight < 0.001f) { ElbowPlayer = null; RestoreBend(); return; }   // reload or inspect: the game owns the hand

            // Harries: weapon-root space. Side: the body frame (yaw only, x right, y up, z forward) at the ribcage,
            // so the hand hangs at the side whatever the spine does.
            Transform root = harries ? __instance.PlayerBones.WeaponRoot.Original : __instance.PlayerBones.Ribcage.Original;
            Quaternion frame = harries ? root.rotation : Quaternion.Euler(0f, __instance.Transform.rotation.eulerAngles.y, 0f);
            Vector3 pos = root.position + frame * (left ? HoldOffsets.LeftPos : harries ? HoldOffsets.HarriesPos : HoldOffsets.SidePos).Value;
            Quaternion rot = frame * Quaternion.Euler((left ? HoldOffsets.LeftRot : harries ? HoldOffsets.HarriesRot : HoldOffsets.SideRot).Value);
            if (left ? HoldOffsets.LeftFlip : harries ? HoldOffsets.HarriesFlip : HoldOffsets.SideFlip) rot *= Quaternion.AngleAxis(180f, Vector3.forward);

            // Harries: blend from the game's target (its weight already holds the grip). Side and HarriesLeft: force the weight.
            if (c.Mode == HoldMode.Harries)
            {
                solver.SetIKPosition(Vector3.Lerp(solver.GetIKPosition(), pos, c.Blend));
                solver.SetIKRotation(Quaternion.Slerp(solver.IKRotation, rot, c.Blend));
            }
            else
            {
                solver.IKPositionWeight = c.Blend;
                solver.IKRotationWeight = c.Blend;
                solver.SetIKPosition(pos);
                solver.SetIKRotation(rot);
            }

            // Shoulder swap: nudge the left (pistol) hand so the pistol sits better in it.
            if (left && limbs[0] != null)
            {
                Vector3 dPos = HoldOffsets.PistolPos.Value, dRot = HoldOffsets.PistolRot.Value;
                if (dPos != Vector3.zero || dRot != Vector3.zero)
                {
                    var s0 = limbs[0].solver;
                    // When the animation owns the hand (weight 0), start from the animated hand and force the weight.
                    bool animated = s0.IKPositionWeight < 0.001f;
                    Vector3 basePos = animated ? s0.bone3.transform.position : s0.GetIKPosition();
                    Quaternion baseRot = animated ? s0.bone3.transform.rotation : s0.IKRotation;
                    s0.SetIKPosition(basePos + frame * (dPos * c.Blend));
                    s0.SetIKRotation(baseRot * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(dRot), c.Blend));
                    if (animated) { s0.IKPositionWeight = 1f; s0.IKRotationWeight = 1f; }
                }
            }

            // Elbow: point it at our goal and fade out the game's animated bend.
            if (!ReferenceEquals(_savedSolver, solver))
            {
                RestoreBend();
                _savedSolver = solver;
                _savedBendWeight = solver.bendModifierWeight;
                _savedBendNormal = solver.bendNormal;
            }
            ElbowGoal = root.position + frame * (left ? HoldOffsets.LeftElbow : harries ? HoldOffsets.HarriesElbow : HoldOffsets.SideElbow).Value;
            ElbowLimb = limb;
            ElbowBlend = c.Blend;
            ElbowPlayer = __instance;
            // IKSolverLimb.SetBendGoalPosition is an empty override, so set the bend normal directly.
            // With the modifier faded out, the solver uses this world-space normal as it is. If it is not set every
            // frame, the elbow plane stays fixed in the world and the arm twists when the player turns.
            Vector3 shoulder = solver.bone1.transform.position;
            Vector3 normal = Vector3.Cross(ElbowGoal - shoulder, solver.GetIKPosition() - shoulder);
            if (normal.sqrMagnitude > 1e-8f) solver.bendNormal = normal;
            solver.bendModifierWeight = _savedBendWeight * (1f - c.Blend);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Offhand IK failed: {e.Message}");
        }
    }

    private static void RestoreBend()
    {
        if (_savedSolver == null) return;
        _savedSolver.bendModifierWeight = _savedBendWeight;
        _savedSolver.bendNormal = _savedBendNormal;
        _savedSolver = null;
    }

    // The elbow goal of the current frame. OffhandElbowPatch re-applies it after the game's AdjustElbows.
    internal static Vector3 ElbowGoal;
    internal static float ElbowBlend;
    internal static Player ElbowPlayer;
    internal static int ElbowLimb;
}

/// <summary>
/// Player.AdjustElbows runs after IkProcess and moves the game's own elbow goal object (strongest while aiming down
/// sights). Move that goal object to our elbow point as well, so aiming does not pull the elbow away.
/// </summary>
public class OffhandElbowPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.AdjustElbows));

    [PatchPostfix]
    public static void Postfix(Player __instance)
    {
        try
        {
            if (OffhandIkPatch.ElbowPlayer != __instance) return;
            Transform[] goals = __instance.PlayerBones.BendGoals;
            int i = OffhandIkPatch.ElbowLimb;
            if (goals == null || goals.Length <= i || goals[i] == null) return;
            goals[i].position = Vector3.Lerp(goals[i].position, OffhandIkPatch.ElbowGoal, OffhandIkPatch.ElbowBlend);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Offhand elbow failed: {e.Message}");
        }
    }
}
