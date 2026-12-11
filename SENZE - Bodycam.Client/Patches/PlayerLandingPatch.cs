using Comfort.Common;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace SenzeBodycam.Patches;

[HarmonyPatch(typeof(Player), nameof(Player.LandingAdjustments))]
internal static class PlayerLandingPatch
{
    [HarmonyPostfix]
    private static void Postfix(Player __instance, float __0)
    {
        var fallThreshold = Singleton<GlobalConfiguration>.Instance.Inertia.FallThreshold;
        if (__instance?.IsYourPlayer == true && __0 >= fallThreshold)
        {
            PatchContext.BodyCamera?.AddImpact(__instance, Mathf.Clamp(__0 / 3f, 0f, 1.5f));
        }
    }
}
