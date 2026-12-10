using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;

namespace FlashlightOffhand.Client;

/// <summary>
/// Soft link to BatteriesRecharged (API version 4+): it drains the held light like a worn one, and calls us back to
/// switch the light off when the battery is empty. Uses reflection only; does nothing when that mod is missing.
/// </summary>
internal static class BatteryCompat
{
    public static void Register()
    {
        try
        {
            Type api = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("BatteriesRecharged.Client.BatteriesRechargedApi", false))
                .FirstOrDefault(t => t != null);
            if (api == null) { Plugin.Verbose("BatteriesRecharged not found: held light does not drain."); return; }
            int version = Convert.ToInt32(api.GetField("Version", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) ?? 0);
            if (version < 4) { Plugin.Log.LogWarning($"BatteriesRecharged API {version} is too old (needs 4): held light does not drain."); return; }

            Func<Player, IEnumerable<Item>> devices = ActiveDevices;
            Action<Item> powerOff = PowerOff;
            api.GetField("ExtraActiveDevices", BindingFlags.Public | BindingFlags.Static).SetValue(null, devices);
            api.GetField("ExtraDevicePowerOff", BindingFlags.Public | BindingFlags.Static).SetValue(null, powerOff);
            Plugin.Log.LogInfo($"BatteriesRecharged API {version}: held light drain linked.");
        }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"BatteriesRecharged link failed: {e.Message}");
        }
    }

    private static IEnumerable<Item> ActiveDevices(Player player)
    {
        var c = Plugin.Current;
        Item item = c != null && c.Player == player ? c.HeldItem : null;
        return item != null ? new[] { item } : Array.Empty<Item>();
    }

    private static void PowerOff(Item item) => Plugin.Current?.PowerOff(item);
}
