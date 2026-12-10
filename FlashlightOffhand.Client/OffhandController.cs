using System;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace FlashlightOffhand.Client;

internal enum HoldMode { None, Harries, Side, HarriesLeft }

/// <summary>
/// One per local player. The light model rides on the left palm bone; IK patches move the hand.
/// Harries = pistol (hand under the right wrist); Side = knife or empty hands (light held at the side).
/// HarriesLeft = pistol in the left stance (shoulder swap): the pistol is in the left hand; the light rides on the
/// right palm, and the right hand braces under the left wrist.
/// Refresh() runs every 0.25 s and on each hands-controller change; Tick() runs every frame.
/// </summary>
internal class OffhandController
{
    private const float BlendTime = 0.15f;

    public readonly Player Player;
    public readonly PalmModel Palm = new PalmModel();

    private HoldMode _mode = HoldMode.None;
    private Item _item;          // the light we hold (null = none)
    private bool _hidden;        // Harries: temporarily hidden (reload)
    private string _lastReason;

    /// <summary>0..1: how much of the hand pose we apply. Eases in and out.</summary>
    public float Blend { get; private set; }
    public HoldMode Mode => _mode;
    /// <summary>The light held now (shown or hidden for a reload), or null.</summary>
    public Item HeldItem => _mode != HoldMode.None ? _item : null;
    public bool IsHarries => _mode == HoldMode.Harries || _mode == HoldMode.HarriesLeft;
    /// <summary>The palm bone the light model rides on.</summary>
    public Transform HoldBone => _mode == HoldMode.HarriesLeft ? Player.PlayerBones.RightPalm : Player.PlayerBones.LeftPalm;
    public bool IsShown => _item != null && !_hidden && _mode != HoldMode.None;
    public bool PenaltyActive => IsHarries && !_hidden;

    public OffhandController(Player player)
    {
        Player = player;
        Player.OnHandsControllerChanged += OnHandsChanged;
    }

    public void Dispose()
    {
        Player.OnHandsControllerChanged -= OnHandsChanged;
        Teardown();
    }

    private void OnHandsChanged(Player.AbstractHandsController oldC, Player.AbstractHandsController newC) => Refresh();

    // ---- Decide what to show ----

    public void Refresh()
    {
        if (Player == null) return;
        Item light = null;
        bool hide = false;
        string reason = Evaluate(out HoldMode want, ref light, ref hide);

        if (reason != _lastReason)
        {
            _lastReason = reason;
            Plugin.Verbose(want != HoldMode.None ? $"Offhand light: {want} {light.ShortName}{(hide ? " (hidden: " + reason + ")" : "")}" : $"Offhand light: none ({reason})");
        }

        if (want != _mode || !ReferenceEquals(light, _item))
        {
            Teardown();
            if (want != HoldMode.None) Setup(want, light);
        }
        if (_mode != HoldMode.None) SetHidden(hide);
    }

    /// <summary>Returns the hold wanted (None = hide) and a reason string (null when shown normally).</summary>
    private string Evaluate(out HoldMode want, ref Item light, ref bool hide)
    {
        want = HoldMode.None;
        if (!Plugin.Enabled.Value) return "disabled";
        Player.AbstractHandsController hc = Player.HandsController;
        if (hc == null) return "no hands controller";

        var type = Player.GetWeaponAnimationType(hc);
        if (type == PlayerAnimator.EWeaponAnimationType.Pistol && hc.Item is Weapon && Plugin.AllowPistols.Value) want = HoldMode.Harries;
        else if (type == PlayerAnimator.EWeaponAnimationType.Knife && Plugin.AllowKnife.Value) want = HoldMode.Side;
        else if (type == PlayerAnimator.EWeaponAnimationType.EmptyHands && Plugin.AllowEmptyHands.Value) want = HoldMode.Side;
        else return "hands: " + type;

        if (hc.Item is Weapon weapon && OffhandFinder.WeaponHasLight(weapon)) { want = HoldMode.None; return "weapon has a light"; }

        light = OffhandFinder.Find(Player.Inventory);
        if (light == null) { want = HoldMode.None; return "no loose flashlight"; }

        var mc = Player.MovementContext;
        if (mc.IsSprintEnabled || mc.PlayerAnimatorGetIsVaulting()) { want = HoldMode.None; return "sprint or vault"; }
        if (want == HoldMode.Side && mc.LeftStanceEnabled) { want = HoldMode.None; return "left stance (side hold)"; }
        if (want == HoldMode.Harries && mc.LeftStanceEnabled) want = HoldMode.HarriesLeft;
        if (want != HoldMode.Side && hc is Player.FirearmController fc && fc.IsInReloadOperation()) { hide = true; return "reload"; }
        return null;
    }

    // ---- Set up and tear down a hold ----

    private void Setup(HoldMode want, Item light)
    {
        try
        {
            if (!Palm.Create(light, want == HoldMode.HarriesLeft ? Player.PlayerBones.RightPalm : Player.PlayerBones.LeftPalm)) return;
            _mode = want;
            _item = light;
            _hidden = false;
            Blend = 0f;
            Player.AIData?.TacticalModeChange(Comp()?.IsActive == true);
            UpdatePenalty();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Show offhand light failed: {e}");
        }
    }

    private void Teardown()
    {
        HoldMode old = _mode;
        _mode = HoldMode.None;
        _item = null;
        Blend = 0f;
        _hidden = false;
        if (old == HoldMode.None) return;
        try
        {
            Palm.Release();
            Player.AIData?.TacticalModeChange(false);
            UpdatePenalty();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Hide offhand light failed: {e}");
        }
    }

    private void SetHidden(bool hide)
    {
        if (hide == _hidden) return;
        _hidden = hide;
        Palm.SetVisible(!hide);
        Player.AIData?.TacticalModeChange(!hide && Comp()?.IsActive == true);
        UpdatePenalty();
    }

    /// <summary>Every frame: ease the hand pose in and out. The hand yields to doors and other body interactions.</summary>
    public void Tick(float dt)
    {
        bool yield = Player.LeftHandInteractionTarget != null || Player.MovementContext.PlayerAnimator.AnimatedInteractions.IsInteractionPlaying;
        float target = (_mode != HoldMode.None && !_hidden && !yield) ? 1f : 0f;
        Blend = Mathf.MoveTowards(Blend, target, dt / BlendTime);
    }

    // ---- Ergonomics ----

    public void UpdatePenalty()
    {
        try
        {
            if (!(Player.HandsController is Player.FirearmController fc)) return;
            fc.RecalculateErgonomic();
            Player.ProceduralWeaponAnimation?.UpdateWeaponVariables();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Ergonomics update failed: {e.Message}");
        }
    }

    // ---- Light control (called from the input patches) ----

    private LightComponent Comp() => _item?.GetItemComponent<LightComponent>();

    /// <summary>T: switch the light on or off. Returns false when the light is not shown (vanilla runs instead).</summary>
    public bool Toggle()
    {
        LightComponent comp = IsShown ? Comp() : null;
        if (comp == null) return false;
        comp.SetLightState(comp.GetLightState(toggleActive: true));
        AfterChange(comp);
        return true;
    }

    /// <summary>Mode key: next mode while the light is on. Returns false when the light is not shown.</summary>
    public bool NextMode()
    {
        LightComponent comp = IsShown ? Comp() : null;
        if (comp == null) return false;
        if (comp.IsActive) comp.SetLightState(comp.GetLightState(switchMod: true));
        AfterChange(comp);
        return true;
    }

    /// <summary>BatteriesRecharged: the held light has no power. Switch it off.</summary>
    public void PowerOff(Item item)
    {
        if (item == null || !ReferenceEquals(item, _item)) return;
        LightComponent comp = Comp();
        if (comp == null || !comp.IsActive) return;
        comp.SetLightState(comp.GetLightState(toggleActive: true));
        ModelLight.Bind(Palm.Model, comp);
        Player.AIData?.TacticalModeChange(false);
        Plugin.Verbose("Offhand light: off (no power)");
    }

    private void AfterChange(LightComponent comp)
    {
        ModelLight.Bind(Palm.Model, comp);
        Player.PlayTacticalSound();
        Player.AIData?.TacticalModeChange(comp.IsActive);
        Plugin.Verbose($"Offhand light: {(comp.IsActive ? "on" : "off")}, mode {comp.SelectedMode}");
    }
}
