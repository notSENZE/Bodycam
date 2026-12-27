# SPT 5 port status — Bodycam 2.0.1

- Baseline: release 1.2.21, commit 149ae9477837c32aadfedd54d9660db40a1eff53.
- Test target: SPT 5.0.0, EFT 1.3.5.1.48982, Unity 6000.5.7f1.
- Build against the installed SPT 5 interop and runtime assemblies. Use SPTInstallPath and SptRuntimeDirectory as in previous builds, with the new installation path.
- The old implementation and release remain in the original repository.

## Release validation

Public 2.0.1 adds the three Doctor fixes (IL2CPP raycast output array, direct Corpse.PlayerBody access and the ~5.0.0 client dependency range) and removes development diagnostic output. The user tested these changes on 2026-12-27 before the final version metadata update. The latest client session, 15:51–16:15, and server log contained no Bodycam errors or warnings; the removed diagnostic messages were absent and all eight patches loaded. This does not independently establish visual correctness of face censorship. The final 2.0.1 metadata update has not received a separate raid test.

### Public 2.0.0 baseline

The confirmed 2.0.15 development build is the source baseline for the public 2.0.0 release. The final raid log recorded all three lens/grain effects active, NVG grain increasing from 0.055 to 0.955, and no Bodycam errors or warnings. The version metadata was reset for the first public SPT 5 release. The untested 2.0.16 Hideout grain change is retained separately and is excluded from this release.

Known limitations: Filmic Noise can remain inactive in the Hideout. Optional mod compatibility and additional combat damage types require further testing.

## Development validation history

The 2.0.x numbers below describe development builds before the public version reset; they are not the public release sequence.

- Client and server compile on .NET 10. Run SPT IL2CPP Doctor against the built client for native patch checks.
- RenderStackPlayerVolume and its volume property APIs exist in the generated metadata. Registration and visual effect ranges are not established by that metadata alone. The values in BodycamRenderEffects are initial tuning values; verify actual appearance and restoration during the first raid.
- Fisheye edge crop has no equivalent parameter in FisheyeVolumeProperty and was removed in 2.0.15.
- Player.ReceiveDamage remains inlined. The 2.0.12 native OnDamageReceived event subscriber replaces the old detour for non-projectile combat damage. Bullet hits remain on ApplyShot. Native grenade-fragment damage was confirmed in the 2.0.12 runtime log. Other combat damage types still require individual testing.
- Verify native object lifetime, MonoBehaviour callbacks, weapon motion restoration, loot alignment, FOV/ADS/LOD, visor restoration, HUD and magazine display, face mosaic, F9/H/F10 and the configuration manager. It uses F1 by default in SPT 5.
- Extreme Weather integration and Freecam compatibility require separate in-game verification.
- Official porting guides: https://wiki.sp-tushonka.com/en/modding/SPT_50_Modding/Porting_Client_Mods_41_to_50 and https://wiki.sp-tushonka.com/en/modding/SPT_50_Modding/Porting_Server_Mods_41_to_50

- First 2.0.0 raid confirmed that camera position, FOV, base motion, weapon movement, weapon actions, flashlight and magazine HUD work. All RenderStack effects were reported missing. 2.0.1 explicitly registers the player volume and rebinds the native visor. Retest lens effects, HUD text and the three unclear motion modules.

- 2.0.1 HUD text confirmed fixed. RenderStack registered but effects remained missing or weak. Detailed movement and landing impact samples were present. PointOfView exceptions during camera transitions are addressed in 2.0.2; renderer effect values are sampled after settings changes.

- 2.0.2 runtime logs confirmed Fisheye and the queried chromatic aberration on the optic renderer only; main renderer color correction stayed disabled during both vision modes. Section 14 was reported functional. 2.0.3 registers Fisheye on the first-person renderer from the native profile, targets the main chromatic effect, and invalidates properties when overrides change. In-game color correction, effect rendering and restoration remain unverified.

- 2.0.3 runtime confirmed working fisheye on the main renderer and active color correction. The vision screenshots showed almost flat color, while logs confirmed saturation clamped to 0 in both modes. SPT 5 native profile assets (sharedassets15.assets, Color Correction, Vignette, Chromatic Aberration) establish neutral contrast/gamma/saturation of 1, vignette start 0.9/end 0.4 and chromatic shift 0.0015. 2.0.4 fixes these mappings, registers chromatic aberration on the main renderer from its existing native profile, and logs motion blur/depth of field. Visual validation and fisheye crop remain pending.

- 2.0.4 runtime confirmed chromatic aberration and reported a black screen when edge vignette was enabled. The native volume normalizes the reversed radii to 0.65 / 0.65. The installed Hidden/Vignette pixel shader (sharedassets15.assets, path ID 343, DXBC) divides by the difference of radial thresholds and multiplies UV distance by intensity. 2.0.5 uses strictly ordered radii based on the UV corner distance and logs the actual shader uniforms to confirm renderer mapping. Normal and NVG visual validation remains pending.

- 2.0.5 runtime confirmed normal edge vignette works, Low-Light is acceptable, and NVG still appears as a green image. The shader log confirms ordered vignette uniforms (start 0.65, end 0.30) for NVG. The installed Hidden/ColorCorrection shader (sharedassets15.assets, path ID 429, DXBC) uses additive brightness, contrast centred at 0.5, inverse gamma, luminance saturation and multiplicative gain after color filtering. The old NVG exposure target is 0.468 EV and gamma offset is 0.455. 2.0.6 translates these to native gamma and gain, sets additive brightness to zero and uses monochrome saturation before tint. The gain wheel conversion and visual equivalence require runtime confirmation.

- 2.0.6 runtime confirmed a native NVG gain of 1.383 in all channels and improved visual appearance. Grain was active (0.510) but visibly too weak. The native Hidden/FilmicNoise shader (sharedassets15.assets, path ID 374, DXBC) uses a two-component grain intensity parameter, one fixed PrismGrain texture (256 x 256, path ID 252) and a time-dependent random factor. It exposes no equivalents for the legacy grain size and luminance-contribution settings. 2.0.7 increases the NVG-only contribution from 0.455 to 0.90 (plus sensor noise, clamped to 1); other modes retain their values. The intensity is initial visual tuning, and the actual shader parameters and effect order are logged for the next test.

- 2.0.7 runtime logs confirm NVG grain at 0.955, with native shader parameters 0.010/0.955 and the grain effect preceding color correction. 2.0.8 removes Low-Light and adds a live Night Vision brightness control from 0 to 3 (default 2). The native color correction shader applies contrast before gamma, so the former contrast of 1.05 clipped inputs below approximately 0.024. Neutral contrast preserves dark detail; adjustable gamma and multiplicative gain amplify it. Visual validation and the usable upper slider range remain pending.

- 2.0.8 runtime confirms improved Night Vision at brightness 2 and the retired Low-Light configuration is absent. 2.0.9 adopts all 12 differing live configuration values as code defaults; Night Vision brightness 2 was already the default.

- 2.0.9 runtime confirmed face censorship and reported duplicated and displaced lens impacts. The source code caps the recorded marks at two. The native Glass Scratch shader (sharedassets15.assets, path ID 365, DXBC) rotates and doubles its UV coordinates, while glassshield_damage2 (path ID 218) contains a single impact and uses repeat wrap mode. The former native visor draw call therefore repeated sections of the same impact. 2.0.10 reads the native material's texture once, feathers its outer border, and renders each recorded mark in screen space around its impact centre. Verify impact count, positioning, resizing and restoration in a populated raid.

- 2.0.10 runtime: the user confirmed that the lens impact marks now work. The latest client log contains detailed movement, shot roll and landing impact samples and no Bodycam warning or error entries. The saved visibility of 0.05 is adopted in 2.0.11; all other current values already match the defaults. Fisheye crop, other damage routes, full visual motion blur/depth testing and optional mod compatibility remain open.

- Doctor 1.1.0 recheck of 2.0.11: 8/8 patches, zero diagnostics. The local runtime (Il2CppInterop 1.6.26, BepInEx be.94) is older than its baseline (1.6.27, be.96). ReceiveDamage is still inlined at RVA 0x25B6BA0 with zero direct callers. Native bytes load the delegate at Player offset 0xE8 and tail-call it when present; add_OnDamageReceived at RVA 0x25B55F0 uses the same offset, and the remove accessor is present. 2.0.12 subscribes to this verified event with a retained native delegate, filters bullet and non-combat damage, and restores the 1.2.21 combat-damage reactions. Test grenade explosion, grenade fragments or other non-projectile combat damage in game, including disabling and re-enabling Bodycam and changing raids.

- 2.0.12 raid log recorded Bodycam non-projectile combat damage event: GrenadeFragment, with camera impact samples. The event subscriber is confirmed. The log also contained repeated Unity errors caused by the unsupported FilmicNoise.GrainTexId material texture diagnostic. 2.0.13 removes that read and the corresponding log field. The grain settings themselves are unchanged. Retest the log after starting a raid.

- 2.0.13 log confirmed no GrainTex errors. A different level/renderer configuration had no native fisheye or filmic noise effect (34 main camera effects rather than 38); a later renderer also lacked chromatic aberration. The native level profiles differ in their image effect lists. 2.0.14 retains mod-owned copies of available native profiles across levels, searches loaded Unity profile assets outside the active stack, and registers missing effects with the native first-person renderer. If a native profile is absent it can be constructed from the loaded shader and, for noise, the PrismGrain texture. The assets' availability in a cold start on the affected level and the native grain volume binding still require runtime confirmation. No game asset file is distributed or modified.

- 2.0.14 runtime acquired all three native profiles and reported fisheye, chromatic aberration and grain active on the tested main renderer, including NVG activation. No Bodycam missing-profile warnings or GrainTex errors. Shader material diagnostics for vignette and grain produced four Unity errors at initial renderer activation; 2.0.15 removes those reads. The remaining shutdown exceptions point to EFT firearm destruction and the UseItemsAnywhere plugin, with no Bodycam stack frame. 2.0.15 also removes the unsupported edge crop and adopts all four differing live defaults. The tested session does not establish every map's profile availability.
