using System;
using UnityEngine;

namespace SenzeBodycam;

public sealed class BodycamWeaponRenderHook : MonoBehaviour
{
    public BodycamWeaponRenderHook(IntPtr pointer) : base(pointer)
    {
    }



    private void OnPreCull()
    {
        PatchContext.BodyCamera?.ApplyWeaponVisualForRender();
    }

    private void OnPostRender()
    {
        PatchContext.BodyCamera?.RestoreWeaponVisualAfterRender();
    }

    private void OnDisable()
    {
        PatchContext.BodyCamera?.RestoreWeaponVisualAfterRender();
    }
}
