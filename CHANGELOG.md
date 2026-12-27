# Changelog

## 2.0.1 — Fixes and quieter logs

- Fixed the face mosaic visibility check to read the actual IL2CPP raycast results instead of an empty managed array.
- Replaced the old field-reflection lookup for corpse bodies with direct access to the generated PlayerBody property.
- Changed the client SPT dependency from an exact 5.0.0 match to the same ~5.0.0 range used by the server mod.
- Removed movement, shot, combat-damage and renderer diagnostic output, including the counters and effect queries used only for those reports. Normal load/toggle messages and warnings remain.
- Updated client, server and update-check version metadata to 2.0.1. Existing camera settings and controls are unchanged; Low-Light and Fisheye Edge Crop remain removed.

## 2.0.0 — SPT 5

- Ported the client to .NET 10, BepInEx 6 and IL2CPP, and updated the server for SPT 5.0.0.
- Restored body-mounted camera movement, wide FOV, weapon reactions, recording HUD, flashlight, magazine checks and face censorship.
- Reworked lens distortion, chromatic aberration, vignette and sensor noise for RenderStack.
- Retained native effect profiles across level changes and registered missing effects on the first-person renderer.
- Reworked Night Vision with an adjustable brightness control. F9 toggles Night Vision; the flashlight remains on H.
- Removed Low-Light mode and the unsupported Fisheye Edge Crop setting.
- Fixed displaced and duplicated lens damage marks and preserved the two-impact limit.
- Restored non-projectile combat damage reactions through the native player damage event. Grenade-fragment damage was confirmed in a raid.
- Adopted the tested configuration as the new defaults.
- Removed unsupported shader diagnostic queries. Confirmed all eight native patches with SPT IL2CPP Doctor 1.1.0.

Known issues are documented in README.md.

## 1.2.21

- Removed the experimental right-lean weapon pose and its diagnostic logging.

## 1.2.13

- Merged General and Bodycam into one F12 section with a single global Enabled switch. F10 now controls that same switch and can turn the mod back on.
- Fixed small-turn camera damping at the currently tested 2-degree range and removed its configuration controls.
- Removed the downward camera-angle limit and its configuration controls entirely.
- Combined Low-Light, Flashlight and Night Vision under one section, with a module switch and the existing F9/H shortcuts.
- Grouped sensor noise, permanent lens smears and damage marks under section 14.
- Separated recording HUD, magazine label and overlay-effect switches; moved the shared HUD scale control to Recording HUD.
- Added a switch at the top of every visible section, including body position, ADS trim, base camera motion and lens effects.
- Separated base and detailed camera-motion contributions so disabling one does not cancel the other. Night Vision retains its own mask and noise when general lens or overlay effects are disabled.
- Preserved existing saved values and fixed flashlight / vision strengths.

### Verification

- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- Loaded the rebuilt client configuration through the installed BepInEx ConfigFile: verified 17 ordered menu sections, a leading module switch in every section, 72 preserved saved values, and no bound entries for the removed controls.
- Visual behaviour and immediate switching still require a live raid test.

## 1.2.12

- Replaced the hard camera dead zone with smooth damping for small turns. Fine look corrections now move the camera and its centred interaction ray instead of being absorbed by an angular threshold.
- Kept the actual look rotation as the spring target so the camera can settle onto it without a persistent dead-zone offset.
- Renamed the F12 controls to Camera Damping and Damping Range, clarified their descriptions, and retained saved configuration values.
- Removed the temporary interaction-ray and pointer diagnostics and their additional UI assembly references.
- Retained the final-camera interaction-ray synchronisation introduced in 1.2.10.

### Verification

- The 1.2.11 raid diagnostics showed the interaction ray and visible pointer at the rendered screen centre with Dead Zone enabled and disabled; measured ray-to-view differences stayed below 0.06 degrees.
- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- The user reported that the new damping and loose-loot targeting appear to work correctly in a live raid.

## 1.2.11

- Added bounded diagnostics for the reported Dead Zone / loose-loot alignment issue. This version does not claim to fix the remaining issue.
- Captures the ray actually passed into the native interaction query and compares it with the rendered camera and the saved Bodycam ray.
- Records the screen position of the native interaction pointer where available.
- Logs two samples after camera activation or a Dead Zone setting change, delayed by one and three seconds. Camera and loot behaviour are unchanged from 1.2.10.

### Verification

- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- Native interaction, query, and pointer method signatures were inspected in the installed game assembly.
- A live raid reproduction with Dead Zone off and on is required to identify the remaining misalignment.

## 1.2.10

- Synchronised loose-loot interaction checks with the completed Bodycam camera update, regardless of which LateUpdate callback runs first.
- Kept the interaction ray tied to the final camera position and screen-centre direction instead of reading a temporary native camera pose.
- Preserved the native interaction distances, loot hitboxes, and camera settings.

### Verification

- Built client and server against the installed SPT 4.1.6 assemblies.
- Verified the native interaction method and its caller in the installed game assembly.
- Live raid verification is still required for stationary looting, camera turns, looking down, ADS, Bodycam off, and Freecam.

## 1.2.9

- Reduced the fixed near-weapon depth of field so the forward part of the gun stays substantially clearer while standing still.
- Restored the original Tarkov visor intensity, active state, and material textures when Bodycam is disabled.
- Restored camera and lens state immediately when Freecam changes the player out of first-person view, even when the normal player-camera update stops.
- A zero Lens Smear Visibility value no longer forces the native visor effect on.

### Verification

- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- Weapon clarity and lens restoration still require a live raid test with Bodycam on/off and Freecam.

## 1.2.8

- Removed branded wording from the F12 category names and used plain descriptions of each function.
- Removed the duplicate hip camera position controls from section 11.2. The hip-only roll control now lives in section 11 as Body Roll.
- Rescaled the four camera movement controls in section 12.2: 1 now produces the previous strength at 2; 0 disables each additional effect, and the new maximum is 3.
- Assigned new setting keys to the rescaled controls so existing values from the old scale cannot load as unexpectedly stronger effects.

### Verification

- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- The new camera movement scale and F12 layout still require live raid verification.

## 1.2.7

- Replaced the top-right HUD emblem with the supplied SENVEC symbol while keeping its visual height and position.
- Gave the settings added in 1.2.6 original SENZE display names and descriptions in the F12 menu. Saved setting keys stay compatible.
- Moved the visible shoulder chains with the gun during render-only weapon sway so the arms and gun remain together.
- Removed the Weapon Inertia setting and its effect.
- Increased camera follow during reloads and magazine checks using actual hand movement, with a stronger hand-focused turn.

### Verification

- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- Arm alignment, optics, and action camera framing still require a live raid test.

## 1.2.6

- Added separate pistol and hip-aim camera positions, a camera rotation dead zone, and a downward viewing limit.
- Added separate controls for step nod, step roll, idle shake, and turn roll.
- Added a second camera shot response and camera jolts from confirmed damage and hard landings. Weapon recoil and player movement remain unchanged.
- Added visual weapon idle and walking motion, turn inertia, hip-fire lift, and close-wall muzzle shove. Weapon transforms are adjusted only while the camera renders, so shot calculations use the native transform.
- Added camera follow based on the actual weapon animation during reloads, rechambering, and checks, plus a subtle look toward the hand during magazine checks.
- Kept corner and doorway tilt removed, as requested.

### Verification

- Client and server compile against the installed SPT 4.1.6 assemblies without warnings or errors.
- The new camera and weapon behavior still needs live raid testing, especially ADS alignment, action transitions, and rendering with optics.

## 1.2.5

Changes since the public 1.2.0 repository state:

- Replaced the former status HUD with the minimal REC, operator, raid time, magazine check, and SENZE logo layout.
- Extended adjustable horizontal FOV to 145 degrees, with the same angle while aiming.
- Kept the F9 Low Light and Night Vision cycle and H flashlight, while fixing their effect strengths in code.
- Changed the lens distortion to a barrel shaped effect and exposed edge crop to reduce stretched edge blur.
- Softened the vignette edge and made the current tested configuration values the defaults.
- Removed corner peeking, rain on lens, camera exposure, highlight bloom, signal flicker, HUD presets, and the ADS camera preset selector. The former Vanilla aiming position remains active.
- Rebased Body Offset X so zero represents the previously tuned camera position; negative values shift the weapon image left and positive values right.
- Removed the former battery and wireless HUD assets and unused weapon motion patch.
- Kept the Bodycam interference API used by SENZE Extreme Weather 1.3.12 for lightning effects.

### Verification

- Client and server projects build for SPT 4.1.6 without warnings or errors.
- The Bodycam and Extreme Weather API signatures were checked against local source.
- Lightning interference and exact weapon centering have not yet been confirmed in a live raid.
