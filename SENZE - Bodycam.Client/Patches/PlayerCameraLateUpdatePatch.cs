using EFT.CameraControl;
using HarmonyLib;
using System.Reflection;
using SPTushonka.Reflection.Patching;

namespace SenzeBodycam.Patches;


internal sealed class PlayerCameraLateUpdatePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(PlayerCameraController), nameof(PlayerCameraController.LateUpdate));

    [PatchPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(PlayerCameraController __instance)
    {
        if (PatchContext.BodyCamera is { } camera)
        {
            camera.Apply(__instance);
            if (!camera.IsActiveFor(__instance.Player))
            {
                return;
            }
            PatchContext.BodycamOverlay?.ApplyCameraEffects(__instance);
            PatchContext.RenderEffects?.Update(camera);
        }
    }
}
