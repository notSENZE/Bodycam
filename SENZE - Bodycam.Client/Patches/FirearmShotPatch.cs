using EFT;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;

namespace SenzeBodycam.Patches;


internal sealed class FirearmShotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.Shot));

    [PatchPostfix]
    private static void Postfix(Player.FirearmController __instance)
    {
        var player = __instance?._player;
        if (player?.IsYourPlayer == true)
        {
            PatchContext.BodyCamera?.AddShotKick(player);
        }
    }
}
