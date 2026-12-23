using System.Reflection;
using System;

using HarmonyLib;

using SPTushonka.Reflection.Patching;

namespace SenzeBodycam.Patches;


internal sealed class AmmoDetailsPatch : ModulePatch
{

    protected override MethodBase GetTargetMethod()
    {
        var ownerType = AccessTools.TypeByName("EFT.GamePlayerOwner");
        return AccessTools.Method(
            ownerType,
            "PlayerOnOnShowAmmoDetails",
            new[] { typeof(int), typeof(int), typeof(int), typeof(string), typeof(bool) });
    }

    [PatchPrefix]
    private static bool Prefix()
    {
        return PatchContext.BodycamOverlay?.ShouldReplaceMagazineCheckDetails() != true;
    }
}
