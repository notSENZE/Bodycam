using EFT;
using EFT.Ballistics;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace SenzeBodycam.Patches;


internal sealed class PlayerApplyShotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player), nameof(Player.ApplyShot));

    [PatchPostfix]
    private static void Postfix(
        Player __instance,
        DamageInfo damageInfo,
        ShotId shotId,
        PlayerHitInfo __result)
    {
        if (__instance == null
            || !__instance.IsYourPlayer
            || __result == null
            || (damageInfo.DamageType & EDamageType.Bullet) == 0)
        {
            return;
        }

        PatchContext.BodycamOverlay?.AddProjectileDamage(damageInfo, shotId);
        PatchContext.BodyCamera?.AddImpact(__instance, Mathf.Clamp(damageInfo.Damage / 55f, 0.3f, 1.5f));
    }
}
