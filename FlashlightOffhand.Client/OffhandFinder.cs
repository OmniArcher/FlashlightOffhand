using System.Collections.Generic;
using EFT.InventoryLogic;

namespace FlashlightOffhand.Client;

/// <summary>Finds the first loose flashlight in the tactical vest or pockets (special slots are inside the pockets item).</summary>
internal static class OffhandFinder
{
    private static readonly EquipmentSlot[] Sources = { EquipmentSlot.TacticalVest, EquipmentSlot.Pockets };

    public static Item Find(Inventory inventory)
    {
        if (inventory?.Equipment == null) return null;
        foreach (EquipmentSlot source in Sources)
        {
            Item container = inventory.Equipment.GetSlot(source)?.ContainedItem;
            if (container == null) continue;
            foreach (Item item in container.GetAllItems())
            {
                if (item == container || !IsLooseLight(item)) continue;
                return item;
            }
        }
        return null;
    }

    /// <summary>True for a flashlight or light/laser combo that is not mounted on a weapon or a helmet.</summary>
    private static bool IsLooseLight(Item item)
    {
        if (!(item.Template is FlashlightTemplate) && !(item.Template is TacticalComboTemplate)) return false;
        if (item.GetItemComponent<LightComponent>() == null) return false;
        // Walk up the parents: a mounted light has a weapon or a headwear item above it.
        // Bounded walk (never a bare while): stops at the equipment root or after 8 levels.
        Item parent = item.CurrentAddress?.Container?.ParentItem;
        for (int depth = 0; parent != null && !(parent is InventoryEquipment) && depth < 8; depth++)
        {
            if (parent is Weapon) return false;
            parent = parent.CurrentAddress?.Container?.ParentItem;
        }
        return true;
    }

    /// <summary>True when the weapon has any light attachment (on or off), including a light/laser combo.</summary>
    public static bool WeaponHasLight(Weapon weapon)
    {
        foreach (Item mod in weapon.GetAllItems())
        {
            if (mod != weapon && mod.GetItemComponent<LightComponent>() != null) return true;
        }
        return false;
    }
}
