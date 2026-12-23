using EFT;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SenzeBodycam.Patches;


internal sealed class GrenadeThrowDirectionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player.BaseGrenadeHandsController), nameof(Player.BaseGrenadeHandsController.ThrowGrenadeInner));

    [PatchPrefix]
    private static void Prefix(Player.BaseGrenadeHandsController __instance, ref Vector3 direction)
    {
        var player = __instance?._player;
        if (PatchContext.BodyCamera != null
            && PatchContext.BodyCamera.TryAdjustGrenadeDirection(
                player,
                direction,
                out var adjustedDirection))
        {
            direction = adjustedDirection;
        }
    }
}
