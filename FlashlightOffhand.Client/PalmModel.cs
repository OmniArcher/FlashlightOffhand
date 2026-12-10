using System;
using Comfort.Common;
using EFT;
using EFT.AssetsManager;
using EFT.InventoryLogic;
using UnityEngine;

namespace FlashlightOffhand.Client;

/// <summary>Binds a pooled model's beams to a light's state (and unbinds it before the model returns to the pool).</summary>
internal static class ModelLight
{
    public static void Bind(Transform model, LightComponent comp)
    {
        if (model == null || comp == null) return;
        var vis = model.GetComponent<TacticalComboVisualController>() ?? model.gameObject.AddComponent<TacticalComboVisualController>();
        vis.LightMod = comp;
        vis.UpdateBeams(true);
    }

    /// <summary>Show the model as off without changing the item's saved state, then unbind it.</summary>
    public static void Unbind(Transform model, LightComponent comp)
    {
        if (model == null) return;
        var vis = model.GetComponent<TacticalComboVisualController>();
        if (vis == null) return;
        if (comp != null)
        {
            bool wasActive = comp.IsActive;
            comp.IsActive = false;
            vis.UpdateBeams(true);
            comp.IsActive = wasActive;
        }
        vis.LightMod = null;
    }
}

/// <summary>Route B: the light model parented straight to the left palm bone (pistol support-hand hold).</summary>
internal class PalmModel
{
    public Transform Model { get; private set; }
    private LightComponent _comp;
    private Quaternion _beamLocalRot = Quaternion.identity;

    public bool Create(Item item, Transform bone)
    {
        try
        {
            Model = Singleton<ObjectsFactory>.Instance.CreateFromPool<Transform>(new ResourceKey { path = item.Prefab.path });
            if (Model == null) return false;
            _comp = item.GetItemComponent<LightComponent>();
            Model.SetParent(bone, false);
            Model.gameObject.SetActive(true);
            Light light = Model.GetComponentInChildren<Light>(true);
            _beamLocalRot = light != null ? Quaternion.Inverse(Model.rotation) * light.transform.rotation : Quaternion.identity;
            if (light == null) Plugin.Verbose("Offhand light model has no Light component: beam axis = model forward.");
            ModelLight.Bind(Model, _comp);
            return true;
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Palm model create failed: {e}");
            Release();
            return false;
        }
    }

    /// <summary>Point the beam along 'aim' and put the model body in the fist at the palm.</summary>
    public void Aim(Quaternion aim, Vector3 gripOffset, Transform palm)
    {
        if (Model == null || !Model.gameObject.activeSelf) return;
        Model.rotation = aim * Quaternion.Inverse(_beamLocalRot);
        Model.position = palm.position + aim * gripOffset;
    }

    public void SetVisible(bool visible)
    {
        if (Model == null || Model.gameObject.activeSelf == visible) return;
        Model.gameObject.SetActive(visible);
    }

    public void Release()
    {
        if (Model == null) return;
        try
        {
            ModelLight.Unbind(Model, _comp);
            AssetPoolObject.ReturnToPool(Model.gameObject);
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Palm model release failed: {e}");
        }
        Model = null;
        _comp = null;
    }
}
