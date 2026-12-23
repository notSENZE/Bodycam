using BepInEx;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using SPTushonka.Reflection.Patching;
using SenzeBodycam.Patches;

namespace SenzeBodycam;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.sptushonka.core", "5.0.0")]
[BepInProcess("EscapeFromTarkov.exe")]
public sealed class Plugin : BasePlugin
{
    internal const string PluginGuid = "com.senze.bodycam";
    internal const string PluginName = "Senze - Bodycam";
    internal const string PluginVersion = "2.0.0";

    private ModulePatch[] _patches;

    public override void Load()
    {
        var settings = new ModConfig(Config);
        var bodyCamera = new BodyCameraController(settings, Log);
        PatchContext.BodyCamera = bodyCamera;
        PatchContext.BodycamOverlay = new BodycamOverlay(settings, bodyCamera, Log);
        PatchContext.RenderEffects = new BodycamRenderEffects(settings, Config, Log);

        ClassInjector.RegisterTypeInIl2Cpp<BodycamWeaponRenderHook>();
        ClassInjector.RegisterTypeInIl2Cpp<FaceMosaicCapture>();
        AddComponent<BodycamBehaviour>();

        _patches = new ModulePatch[]
        {
            new PlayerCameraLateUpdatePatch(),
            new PlayerInteractionRayPatch(),
            new PlayerInteractionCastPatch(),
            new FirearmShotPatch(),
            new PlayerApplyShotPatch(),
            new PlayerLandingPatch(),
            new GrenadeThrowDirectionPatch(),
            new AmmoDetailsPatch()
        };

        foreach (var patch in _patches)
        {
            patch.Enable();
        }

        Log.LogInfo($"{PluginName} {PluginVersion} loaded for SPT 5.0.0.");
    }

    public override bool Unload()
    {
        if (_patches != null)
        {
            foreach (var patch in _patches)
            {
                patch.Disable();
            }
        }

        PatchContext.RenderEffects?.Dispose();
        PatchContext.RenderEffects = null;
        PatchContext.BodycamOverlay?.Dispose();
        PatchContext.BodyCamera?.Reset();
        PatchContext.BodycamOverlay = null;
        PatchContext.BodyCamera = null;
        return true;
    }
}
