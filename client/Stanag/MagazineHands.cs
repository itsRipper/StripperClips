using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace StripperClips.Stanag;

// EFT's controller factory is generic and only works with types compiled into EFT, so EFT's own
// UsableItemController is patched instead of subclassed.
internal static class MagazineHands
{
    // One entry per loading player: co-op observers present other players' loading beside the local one.
    private static readonly List<(Player.UsableItemController Hands, Action Release)> Active = new List<(Player.UsableItemController, Action)>();

    internal static bool IsActive(Player.AbstractHandsController? hands) => IndexOf(hands) >= 0;

    private static int IndexOf(Player.AbstractHandsController? hands)
    {
        for (var i = 0; i < Active.Count; i++)
            if (ReferenceEquals(Active[i].Hands, hands)) return i;
        return -1;
    }

    internal static Player.UsableItemController Create(Player owner, Item item, Func<Item, Player, UnityEngine.GameObject> prefab, Action release)
    {
        var hands = Player.ItemHandsController.CreateItemHandsController<Player.UsableItemController>(owner, item, prefab);
        Active.RemoveAll(entry => entry.Hands == null);      // destroyed with the last raid's world
        Active.Add((hands, release));
        Player.UsableItemController.Setup(hands, owner);
        return hands;
    }

    internal static void Install()
    {
        new DropPatch().Enable();
        new DestroyPatch().Enable();
    }

    private sealed class DropPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player.UsableItemController), nameof(Player.UsableItemController.Drop));

        [PatchPrefix]
        private static bool Prefix(Player.UsableItemController __instance, Il2CppSystem.Action callback, bool fastDrop)
        {
            if (!IsActive(__instance)) return true;
            __instance.Destroyed = true;
            __instance.CurrentOperation.HideWeapon(callback, fastDrop);
            return false;
        }
    }

    private sealed class DestroyPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player.UsableItemController), nameof(Player.UsableItemController.Destroy));

        [PatchPrefix]
        private static void Prefix(Player.UsableItemController __instance)
        {
            var index = IndexOf(__instance);
            if (index < 0) return;
            var release = Active[index].Release;
            Active.RemoveAt(index);
            release();
        }
    }
}
