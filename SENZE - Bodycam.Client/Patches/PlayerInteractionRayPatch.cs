using EFT;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SenzeBodycam.Patches;


internal sealed class PlayerInteractionRayPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.PropertyGetter(typeof(Player), nameof(Player.InteractionRay));

    [PatchPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Player __instance, ref Ray __result)
    {
        if (PatchContext.BodyCamera != null
            && PatchContext.BodyCamera.TryGetInteractionRay(__instance, out var bodycamRay))
        {
            __result = bodycamRay;
        }
    }
}
