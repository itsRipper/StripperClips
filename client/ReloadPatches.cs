using System;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using SPTushonka.Reflection.Patching;

namespace StripperClips;

internal static class ReloadPatches
{
    internal static Func<bool> PreferClips = () => true;

    public static void Install()
    {
        new FindAmmoPatch().Enable();
        new SwitchMagazinePatch().Enable();
        new ReloadWithAmmoPatch().Enable();
        new SetTriggerPressedPatch().Enable();
        new SetAimPatch().Enable();
        new ToggleAimPatch().Enable();
        foreach (var name in new[] { nameof(Player.FirearmController.CheckChamber), nameof(Player.FirearmController.CheckAmmo),
                     nameof(Player.FirearmController.ExamineWeapon), nameof(Player.FirearmController.CheckFireMode) })
            new RefuseWhileBusyPatch(name).Enable();
        new RefuseWhileBusyPatch(nameof(Player.FirearmController.CanStartReload), typeof(bool)).Enable();
        new RefuseWhileBusyPatch(nameof(Player.FirearmController.ChangeFireMode), typeof(Weapon.EFireMode)).Enable();
        // These overrides contain an inlined copy of the base method, so the patches above never see them.
        new RefuseWhileBusyPatch(typeof(ClientFirearmController), nameof(ClientFirearmController.CheckChamber)).Enable();
        new RefuseWhileBusyPatch(typeof(ClientFirearmController), nameof(ClientFirearmController.CheckFireMode)).Enable();
        new RefuseWhileBusyPatch(typeof(ClientFirearmController), nameof(ClientFirearmController.ChangeFireMode), typeof(Weapon.EFireMode)).Enable();
    }

    private sealed class FindAmmoPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(AmmoSelector), nameof(AmmoSelector.FindAmmoForWeapon));

        [PatchPostfix]
        private static void Postfix(InventoryController controller, Weapon weapon, ref IEnumerable<Item> __result) => FindAmmoPost(controller, weapon, ref __result);
    }

    private sealed class SwitchMagazinePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(GamePlayerOwner), nameof(GamePlayerOwner.SwitchMagazine));

        [PatchPrefix]
        private static bool Prefix(GamePlayerOwner __instance, Item item) => SwitchMagazinePre(__instance, item);
    }

    private sealed class ReloadWithAmmoPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.ReloadWithAmmo));

        [PatchPrefix]
        private static bool Prefix(FirearmHandsInputTranslator __instance, Weapon weapon, ref bool __result) => ReloadWithAmmoPre(__instance, weapon, ref __result);
    }

    private sealed class SetTriggerPressedPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(Player.FirearmController), nameof(Player.FirearmController.SetTriggerPressed), new[] { typeof(bool) });

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController __instance, bool pressed) => !(pressed && StripperReload.Busy(__instance));
    }

    private sealed class SetAimPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(Player.FirearmController), nameof(Player.FirearmController.SetAim), new[] { typeof(bool) });

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController __instance, bool value) => !(value && StripperReload.Busy(__instance));
    }

    private sealed class ToggleAimPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(Player.FirearmController), nameof(Player.FirearmController.ToggleAim));

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController __instance) => !StripperReload.Busy(__instance);
    }

    private sealed class RefuseWhileBusyPatch : ModulePatch
    {
        private readonly Type _type;
        private readonly string _method;
        private readonly Type[] _parameters;

        public RefuseWhileBusyPatch(string method, params Type[] parameters) : this(typeof(Player.FirearmController), method, parameters) { }

        public RefuseWhileBusyPatch(Type type, string method, params Type[] parameters) : base(nameof(RefuseWhileBusyPatch) + "." + type.Name + "." + method)
        {
            _type = type;
            _method = method;
            _parameters = parameters;
        }

        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(_type, _method, _parameters);

        [PatchPrefix]
        private static bool Prefix(Player.FirearmController __instance, ref bool __result)
        {
            if (!StripperReload.Busy(__instance)) return true;
            __result = false;
            return false;
        }
    }

    private static void FindAmmoPost(InventoryController controller, Weapon weapon, ref IEnumerable<Item> __result)
    {
        var player = Owner(controller);
        if (player == null) return;
        var clips = StripperReload.Usable(player, weapon);
        if (clips.Count == 0) return;
        var found = new List<Item>();
        foreach (var clip in clips) found.Add(clip);
        if (__result != null) foreach (var item in __result) found.Add(item);
        __result = found.Cast<IEnumerable<Item>>();
    }

    private static bool SwitchMagazinePre(GamePlayerOwner __instance, Item item)
    {
        if (!(item is Magazine clip) || !Catalog.IsClip(clip.TemplateId)) return true;
        StripperReload.TryStart(__instance.Player, clip);
        return false;
    }

    // EFT reaches this path after its magazine-swap decision.
    private static bool ReloadWithAmmoPre(FirearmHandsInputTranslator __instance, Weapon weapon, ref bool __result)
    {
        if (!PreferClips()) return true;
        var player = __instance._player;
        var clips = StripperReload.Usable(player, weapon);
        var magazine = weapon.GetCurrentMagazine();
        if (clips.Count == 0 || magazine == null) return true;
        var pick = Pure.ReloadRules.PickClip(clips.ConvertAll(c => c.Count), magazine.Count, magazine.MaxCount);
        if (pick < 0) return true;
        if (!StripperReload.TryStart(player, clips[pick])) return true;
        __result = true;
        return false;
    }

    private static Player? Owner(InventoryController controller)
    {
        var current = StripperReload.LocalPlayer;
        return current != null && ReferenceEquals(current.InventoryController, controller) ? current : null;
    }
}
