# SENZE Bodycam

My mods are no longer available on The Forge. For support, please use my [Discord](https://discord.gg/PD5TPQFKpa). The Forge may not provide support for mods released elsewhere.

SENZE Bodycam adds a body mounted first person camera and a recording overlay to SPT 5.0.0.

## Installation

Extract the release archive into the SPT installation folder. It contains the client plugin under `BepInEx/plugins` and the server mod under `SPT_Runtime/user/mods`.

- **SPT version:** 5.0.0 (EFT 1.3.5.1.48982)
- **Required mods:** none
- **Optional integration:** Extreme Weather API retained. A compatible SPT 5 build is required and joint testing is pending.
- **FIKA compatibility:** not verified

## Features

- Body mounted camera with configurable position, camera weight, soft damping for small look corrections, movement response, and visual shot reaction. The shot reaction does not change weapon recoil.
- Adjustable horizontal FOV from 120 to 145 degrees, including while aiming.
- Barrel shaped lens distortion, chromatic aberration, motion blur, vignette, lens smears, sensor noise, and damage marks.
- Minimal recording HUD with operator name, raid date and time, SENVEC logo, and magazine check label.
- Night Vision toggled with F9, with adjustable brightness in the mod settings.
- Weak, wide bodycam flashlight toggled with H.
- Optional face and eye mosaic.
- F10 controls the single global mod switch. Each F1 mod-settings section has its own switch; recording HUD, magazine label, lens effects and camera modules can be disabled independently.

## Port status

Bodycam 2.0.0 is the first SPT 5.0.0 release. See PORTING_STATUS.md for the port validation history.

## Known issues

- Filmic Noise may remain inactive in the Hideout when the active level profile does not bind it. Sensor noise and NVG grain were confirmed in the final raid test.

- Additional non-projectile damage types remain to be tested individually. The native player damage event was confirmed in a grenade-fragment test.
- Motion blur and fixed near-weapon depth of field are enabled in the renderer; their visual appearance has not been fully verified.
- Extreme Weather, Freecam and FIKA compatibility require in-game verification.

## Notes

The bodycam flashlight and Night Vision are supporting tools. They are not intended to replace tactical lights or dedicated night vision equipment.

Extreme Weather is optional. Without it, Bodycam works normally; lightning interference is simply unavailable. The integration needs a matching installed Extreme Weather client plugin and has not yet been verified in a live raid for this release.

## Bug reports

Please include a description of the problem, BepInEx and server logs, and screenshots or video if available. You can report issues on [Discord](https://discord.gg/PD5TPQFKpa).
