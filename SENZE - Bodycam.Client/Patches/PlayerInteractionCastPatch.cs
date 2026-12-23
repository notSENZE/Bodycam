using EFT;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;

namespace SenzeBodycam.Patches;


internal sealed class PlayerInteractionCastPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.InteractionRaycast));

    [PatchPrefix]
    private static bool Prefix(Player __instance)
    {
        return PatchContext.BodyCamera == null
            || !PatchContext.BodyCamera.DeferInteractionCast(__instance);
    }
}
