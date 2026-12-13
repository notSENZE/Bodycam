using EFT;
using HarmonyLib;

namespace SenzeBodycam.Patches;

[HarmonyPatch(typeof(Player), nameof(Player.InteractionRaycast))]
internal static class PlayerInteractionCastPatch
{
    [HarmonyPrefix]
    private static bool Prefix(Player __instance)
    {
        return PatchContext.BodyCamera == null
            || !PatchContext.BodyCamera.DeferInteractionCast(__instance);
    }
}
