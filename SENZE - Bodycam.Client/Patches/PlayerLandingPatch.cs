using Comfort.Common;
using EFT;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SenzeBodycam.Patches;


internal sealed class PlayerLandingPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.LandingAdjustments));

    [PatchPostfix]
    private static void Postfix(Player __instance, float __0)
    {
        var fallThreshold = Singleton<GlobalConfiguration>.Instance.Inertia.FallThreshold;
        if (__instance?.IsYourPlayer == true && __0 >= fallThreshold)
        {
            PatchContext.BodyCamera?.AddImpact(__instance, Mathf.Clamp(__0 / 3f, 0f, 1.5f));
        }
    }
}
