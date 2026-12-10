using System.Reflection;
using BepInEx.Configuration;
using EFT;
using EFT.CameraControl;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace FlashlightOffhand.Client.Patches;

/// <summary>
/// Debug tool: a key puts the camera in front of the player, looking back at them, and shows the full third-person body.
/// Mouse look still turns the player. Press the key again to return to the normal view.
/// </summary>
internal static class FrontCamera
{
    public static ConfigEntry<KeyboardShortcut> Key;
    public static ConfigEntry<float> Distance;
    public static ConfigEntry<float> Height;

    public static bool Active { get; private set; }
    private static Player _player;

    public static void Bind(ConfigFile cfg)
    {
        Key = cfg.Bind("Debug", "Front camera key", new KeyboardShortcut(KeyCode.F8),
            new ConfigDescription("Toggles a debug camera in front of the player, looking back at them (full body visible).", null,
                new ConfigurationManagerAttributes { IsAdvanced = true, Order = 20 }));
        Distance = cfg.Bind("Debug", "Front camera distance", 1.8f,
            new ConfigDescription("Metres in front of the player.", new AcceptableValueRange<float>(0.6f, 5f), new ConfigurationManagerAttributes { IsAdvanced = true, Order = 19 }));
        Height = cfg.Bind("Debug", "Front camera height", 0.1f,
            new ConfigDescription("Metres above the chest.", new AcceptableValueRange<float>(-0.8f, 1.5f), new ConfigurationManagerAttributes { IsAdvanced = true, Order = 18 }));
    }

    /// <summary>Called every frame from the plugin with the local player (or null).</summary>
    public static void Tick(Player player)
    {
        if (Active && (player == null || player != _player)) Stop();
        if (player != null && Key.Value.IsDown()) { if (Active) Stop(); else Start(player); }
    }

    private static void Start(Player player)
    {
        _player = player;
        Active = true;
        player.PointOfView = EPointOfView.ThirdPerson;
        Application.onBeforeRender -= Apply;
        Application.onBeforeRender += Apply;
        Plugin.Verbose("Front camera on");
    }

    public static void Stop()
    {
        if (!Active) return;
        Active = false;
        Application.onBeforeRender -= Apply;
        if (_player != null) _player.PointOfView = EPointOfView.FirstPerson;
        _player = null;
        Plugin.Verbose("Front camera off");
    }

    /// <summary>The player's camera, saved by FrontCameraPatch.</summary>
    internal static Camera Cam;

    /// <summary>
    /// Runs just before rendering, after every LateUpdate, so other mods (or the game's third-person camera) that
    /// move the camera later in the frame cannot undo our placement.
    /// </summary>
    internal static void Apply()
    {
        try
        {
            Player p = _player;
            if (!Active || p == null || Cam == null) return;
            Vector3 pivot = p.PlayerBones.Ribcage.Original.position + Vector3.up * Height.Value;
            Vector3 flat = p.LookDirection;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            flat.Normalize();
            Vector3 pos = pivot + flat * Distance.Value;
            Cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pivot - pos));
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogError($"Front camera failed: {e.Message}");
            Stop();
        }
    }
}

/// <summary>Runs after the game places the camera each frame, and moves it in front of the player.</summary>
public class FrontCameraPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(PlayerCameraController), nameof(PlayerCameraController.LateUpdate));

    [PatchPostfix]
    public static void Postfix(PlayerCameraController __instance)
    {
        if (__instance.Player == null || !__instance.Player.IsYourPlayer) return;
        FrontCamera.Cam = __instance.Camera;
        FrontCamera.Apply();
    }
}
