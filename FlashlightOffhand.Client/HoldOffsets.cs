using BepInEx.Configuration;
using UnityEngine;

namespace FlashlightOffhand.Client;

/// <summary>Three float F12 sliders (X, Y, Z) that read as one Vector3.</summary>
internal sealed class Vec3Slider
{
    private readonly ConfigEntry<float> _x, _y, _z;
    private readonly Vector3 _fixed;

    /// <summary>A fixed value with no F12 entry.</summary>
    public Vec3Slider(Vector3 value) { _fixed = value; }

    public Vec3Slider(ConfigFile cfg, string name, string desc, Vector3 def, float range, int order)
    {
        _x = Make(cfg, name, "X", desc, def.x, range, order);
        _y = Make(cfg, name, "Y", desc, def.y, range, order - 1);
        _z = Make(cfg, name, "Z", desc, def.z, range, order - 2);
    }

    private static ConfigEntry<float> Make(ConfigFile cfg, string name, string axis, string desc, float def, float range, int order) =>
        cfg.Bind("Pose", $"{name} {axis}", def,
            new ConfigDescription($"{desc} ({axis} axis)", new AcceptableValueRange<float>(-range, range),
                new ConfigurationManagerAttributes { IsAdvanced = true, Order = order }));

    public Vector3 Value => _x == null ? _fixed : new Vector3(_x.Value, _y.Value, _z.Value);
}

/// <summary>F12 (advanced) sliders for where the left hand goes in each hold. Read live every frame.</summary>
internal static class HoldOffsets
{
    public static Vec3Slider HarriesPos, HarriesRot, SidePos, SideRot, GripOffset, SideGrip, HarriesElbow, SideElbow, LeftPos, LeftRot, LeftElbow, LeftGrip;
    public const bool LeftFlip = false;
    public const bool SideFlip = false;
    public const bool HarriesFlip = false;
    public const float SidePitch = 15f;
    public static Vec3Slider PistolPos, PistolRot;

    public static void Bind(ConfigFile cfg)
    {
        // Harries (normal stance): tuned in game on 2026-12-10, fixed (no F12 entry).
        HarriesPos = new Vec3Slider(new Vector3(0.0363f, -0.4155f, -0.1667f));
        HarriesRot = new Vec3Slider(new Vector3(270f, 0f, 122.5f));
        // Side hold (knife / empty hands): deferred; the last tuned values, fixed (no F12 entry).
        SidePos = new Vec3Slider(new Vector3(-0.2817f, 0.1615f, 0.2892f));
        SideRot = new Vec3Slider(new Vector3(25.14f, 201.13f, 309.30f));
        GripOffset = new Vec3Slider(new Vector3(0.0873f, 0.0817f, -0.0085f));
        SideGrip = new Vec3Slider(new Vector3(0.1004f, 0.0648f, 0.0798f));
        HarriesElbow = new Vec3Slider(new Vector3(-0.25f, -0.20f, -0.25f));
        SideElbow = new Vec3Slider(new Vector3(-1f, -1f, -1f));
        // Left stance (shoulder swap): the pistol is in the left hand, the light in the right hand. Tuned in game, fixed.
        LeftPos = new Vec3Slider(new Vector3(-0.1678f, -0.4108f, -0.1761f));
        LeftRot = new Vec3Slider(new Vector3(246.34f, 74.37f, -71.80f));
        LeftElbow = new Vec3Slider(new Vector3(0.25f, -0.20f, -0.25f));
        LeftGrip = new Vec3Slider(new Vector3(-0.1080f, 0.0479f, 0.0910f));
        PistolPos = new Vec3Slider(new Vector3(-0.0113f, 0.0188f, 0.0169f));
        PistolRot = new Vec3Slider(new Vector3(17.75f, 6.76f, -0.85f));
    }
}
