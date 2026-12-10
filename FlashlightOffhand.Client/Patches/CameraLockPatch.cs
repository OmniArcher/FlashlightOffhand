using System.Reflection;
using BepInEx.Bootstrap;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace FlashlightOffhand.Client.Patches;

/// <summary>True while the F12 (ConfigurationManager) window is open. Reflection only: no hard reference.</summary>
internal static class ConfigWindow
{
    private static bool _resolved;
    private static object _instance;
    private static PropertyInfo _prop;

    public static bool IsOpen
    {
        get
        {
            if (!_resolved)
            {
                _resolved = true;
                if (Chainloader.PluginInfos.TryGetValue("com.bepis.bepinex.configurationmanager", out var info) && info.Instance != null)
                {
                    _instance = info.Instance;
                    _prop = _instance.GetType().GetProperty("DisplayingWindow", BindingFlags.Public | BindingFlags.Instance);
                }
                if (_prop == null) Plugin.Log.LogWarning("Camera lock: ConfigurationManager (F12) not found, the lock stays off.");
            }
            return _prop != null && _instance != null && (bool)_prop.GetValue(_instance, null);
        }
    }
}

/// <summary>Freezes mouse look while the F12 window is open, so the view stays steady during pose tuning.</summary>
public class CameraLockPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.Rotate));

    [PatchPrefix]
    public static bool Prefix(Player __instance)
    {
        if (!Plugin.LockCameraInF12.Value) return true;
        var c = Plugin.Current;
        if (c == null || c.Player != __instance) return true;
        return !ConfigWindow.IsOpen;
    }
}
