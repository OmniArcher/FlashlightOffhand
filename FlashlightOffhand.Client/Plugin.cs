using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace FlashlightOffhand.Client;

/// <summary>
/// Entry point. A loose flashlight (rig, pockets, special slots) is shown in the LEFT hand
/// while the right hand holds a pistol, a knife, a grenade, or nothing. Step 1: show/hide the model only.
/// </summary>
[BepInPlugin(Guid, Name, Version)]
[BepInDependency("com.SPT.core", BepInDependency.DependencyFlags.HardDependency)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "com.omnia.flashlightoffhand";
    public const string Name = "FlashlightOffhand";
    public const string Version = "1.0.0";

    internal static ManualLogSource Log;
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> VerboseLog;
    internal static ConfigEntry<bool> AllowPistols;
    internal static ConfigEntry<bool> AllowKnife;
    internal static ConfigEntry<bool> AllowEmptyHands;
    internal static ConfigEntry<bool> KeepLightOn;
    internal static ConfigEntry<float> ErgoPenalty;
    internal static ConfigEntry<bool> LockCameraInF12;

    /// <summary>The controller of the local player (null outside a raid).</summary>
    internal static OffhandController Current;

    private OffhandController _controller;
    private float _nextPoll;

    internal static void Verbose(string message)
    {
        if (VerboseLog?.Value == true) Log.LogInfo(message);
    }

    private void Awake()
    {
        Log = Logger;
        Enabled = Config.Bind("General", "Enabled", true,
            new ConfigDescription("Turns FlashlightOffhand on or off.", null, new ConfigurationManagerAttributes { Order = 100 }));
        VerboseLog = Config.Bind("Debug", "Verbose log", false,
            new ConfigDescription("Writes test details to BepInEx\\LogOutput.log.", null, new ConfigurationManagerAttributes { IsAdvanced = true }));
        AllowPistols = Config.Bind("Hands", "Allow pistols", true, "Show the offhand light while a pistol or revolver is in hand.");
        AllowKnife = Config.Bind("Hands", "Allow knife", false, "Show the offhand light while a knife is in hand (side hold, experimental).");
        AllowEmptyHands = Config.Bind("Hands", "Allow empty hands", false, "Show the offhand light with empty hands (side hold, experimental).");
        KeepLightOn = Config.Bind("Hands", "Keep light on when switching hands", true, "If off, the light turns off each time the model hides.");

        ErgoPenalty = Config.Bind("Balance", "Ergonomics penalty %", 10f,
            new ConfigDescription("Pistol ergonomics lost while the offhand light is shown.", new AcceptableValueRange<float>(0f, 50f)));
        ErgoPenalty.SettingChanged += (_, _) => Current?.UpdatePenalty();
        HoldOffsets.Bind(Config);
        LockCameraInF12 = Config.Bind("Debug", "Lock camera while F12 is open", true,
            new ConfigDescription("Freezes mouse look while this settings window is open.", null, new ConfigurationManagerAttributes { IsAdvanced = true }));
        new Patches.CameraLockPatch().Enable();
        Patches.FrontCamera.Bind(Config);
        new Patches.FrontCameraPatch().Enable();

        new Patches.OffhandIkPatch().Enable();
        new Patches.OffhandElbowPatch().Enable();
        new Patches.BeamAimPatch().Enable();
        new Patches.ErgonomicsPatch().Enable();
        new Patches.OffhandInputPatch().Enable();
        new Patches.KnifeInputPatch().Enable();
        new Patches.FirearmInputPatch().Enable();
        Log.LogInfo($"{Name} {Version} loaded.");
    }

    // Start runs after every plugin's Awake, so BatteriesRecharged is loaded by then.
    private void Start() => BatteryCompat.Register();

    private void Update()
    {
        // Find the local player. Make a new controller when the player changes (new raid).
        Player player = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance.MainPlayer : null;
        if (_controller != null && _controller.Player != player)
        {
            _controller.Dispose();
            _controller = null;
            Current = null;
        }
        Patches.FrontCamera.Tick(player != null && player.IsYourPlayer ? player : null);
        if (player == null || !player.IsYourPlayer) return;
        if (_controller == null) { _controller = new OffhandController(player); Current = _controller; }

        try { _controller.Tick(Time.deltaTime); }
        catch (System.Exception e) { Log.LogError($"Tick failed: {e.Message}"); }

        if (Time.unscaledTime < _nextPoll) return;
        _nextPoll = Time.unscaledTime + 0.25f;
        try { _controller.Refresh(); }
        catch (System.Exception e) { Log.LogError($"Refresh failed: {e}"); _nextPoll = Time.unscaledTime + 5f; }
    }

    private void OnDestroy() { _controller?.Dispose(); Current = null; }
}
