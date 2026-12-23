using System;
using UnityEngine;

namespace SenzeBodycam;

public sealed class BodycamBehaviour : MonoBehaviour
{
    public BodycamBehaviour(IntPtr pointer) : base(pointer)
    {
    }

    private void Update()
    {
        PatchContext.BodyCamera?.UpdateInput();
        PatchContext.BodyCamera?.RefreshActiveView();
        PatchContext.BodycamOverlay?.RefreshLensState();
        PatchContext.RenderEffects?.RefreshNativeProfiles();
        if (PatchContext.BodyCamera is { } camera && !camera.ShouldDrawOverlay)
        {
            PatchContext.RenderEffects?.Reset();
        }
    }

    private void OnGUI()
    {
        PatchContext.BodycamOverlay?.Draw();
    }
}
