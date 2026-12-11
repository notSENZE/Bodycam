using UnityEngine;

namespace SenzeBodycam;

internal sealed class BodycamWeaponRenderHook : MonoBehaviour
{
    internal BodyCameraController Controller { get; set; }

    private void OnPreCull()
    {
        Controller?.ApplyWeaponVisualForRender();
    }

    private void OnPostRender()
    {
        Controller?.RestoreWeaponVisualAfterRender();
    }

    private void OnDisable()
    {
        Controller?.RestoreWeaponVisualAfterRender();
    }
}
