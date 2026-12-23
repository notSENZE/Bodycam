using System.ComponentModel;
using BepInEx.Configuration;
using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;
using UnityEngine;

namespace SenzeBodycam;

internal sealed class ModConfig
{
    internal ConfigEntry<bool> ModEnabled { get; }

    internal ConfigEntry<KeyboardShortcut> ToggleBodyCameraKey { get; }
    internal ConfigEntry<bool> BodyPositionEnabled { get; }
    internal ConfigEntry<bool> AdsPositionEnabled { get; }
    internal ConfigEntry<float> CameraSideways { get; }
    internal ConfigEntry<float> CameraVertical { get; }
    internal ConfigEntry<float> CameraForward { get; }
    internal ConfigEntry<float> AdsOffsetX { get; }
    internal ConfigEntry<float> AdsOffsetY { get; }
    internal ConfigEntry<float> AdsOffsetZ { get; }
    internal ConfigEntry<bool> WideFieldOfViewEnabled { get; }
    internal ConfigEntry<float> HorizontalFieldOfView { get; }
    internal ConfigEntry<bool> CameraMotionEnabled { get; }
    internal ConfigEntry<float> CameraWeight { get; }
    internal ConfigEntry<float> MovementIntensity { get; }
    internal ConfigEntry<float> ShotReaction { get; }
    internal ConfigEntry<bool> PistolPositionEnabled { get; }
    internal ConfigEntry<float> PistolOffsetX { get; }
    internal ConfigEntry<float> PistolOffsetY { get; }
    internal ConfigEntry<float> PistolOffsetZ { get; }
    internal ConfigEntry<float> BodyRoll { get; }
    internal ConfigEntry<bool> DetailedCameraMotionEnabled { get; }
    internal ConfigEntry<float> StepNod { get; }
    internal ConfigEntry<float> StepRoll { get; }
    internal ConfigEntry<float> IdleShake { get; }
    internal ConfigEntry<float> TurnRoll { get; }
    internal ConfigEntry<bool> CameraImpactsEnabled { get; }
    internal ConfigEntry<float> ImpactStrength { get; }
    internal ConfigEntry<bool> SecondaryShotReactionEnabled { get; }
    internal ConfigEntry<float> SecondaryShotReaction { get; }
    internal ConfigEntry<bool> WeaponMotionEnabled { get; }
    internal ConfigEntry<float> WeaponMotionStrength { get; }
    internal ConfigEntry<float> HipFireRaise { get; }
    internal ConfigEntry<float> MuzzleShove { get; }
    internal ConfigEntry<bool> WeaponActionCameraEnabled { get; }
    internal ConfigEntry<float> WeaponActionFollow { get; }
    internal ConfigEntry<float> MagazineLook { get; }
    internal ConfigEntry<bool> SupportToolsEnabled { get; }
    internal ConfigEntry<KeyboardShortcut> ToggleNightVisionKey { get; }
    internal ConfigEntry<bool> NightVisionEnabled { get; }
    internal ConfigEntry<float> NightVisionBrightness { get; }
    internal ConfigEntry<KeyboardShortcut> ToggleFlashlightKey { get; }

    internal ConfigEntry<bool> OverlayEffectsEnabled { get; }
    internal ConfigEntry<bool> LensEffectsEnabled { get; }
    internal ConfigEntry<bool> RecordingHudEnabled { get; }
    internal ConfigEntry<float> SensorNoiseStrength { get; }
    internal ConfigEntry<bool> FisheyeEffectEnabled { get; }
    internal ConfigEntry<float> FisheyeStrength { get; }
    internal ConfigEntry<float> ChromaticAberrationStrength { get; }
    internal ConfigEntry<float> MotionBlurStrength { get; }
    internal ConfigEntry<float> EdgeVignetteStrength { get; }
    internal ConfigEntry<float> LensSmearStrength { get; }
    internal ConfigEntry<float> OverlayScale { get; }
    internal ConfigEntry<float> RecordingLabelOffsetX { get; }
    internal ConfigEntry<float> RecordingLabelOffsetY { get; }
    internal ConfigEntry<float> RecordingLabelScale { get; }
    internal ConfigEntry<float> RecordingTextOffsetX { get; }
    internal ConfigEntry<float> RecordingTextOffsetY { get; }
    internal ConfigEntry<float> RecordingTextScale { get; }
    internal ConfigEntry<float> SenzeLogoOffsetX { get; }
    internal ConfigEntry<float> SenzeLogoOffsetY { get; }
    internal ConfigEntry<float> SenzeLogoScale { get; }
    internal ConfigEntry<bool> MagazineCheckLabelEnabled { get; }
    internal ConfigEntry<float> MagazineCheckLabelOffsetX { get; }
    internal ConfigEntry<float> MagazineCheckLabelOffsetY { get; }
    internal ConfigEntry<float> MagazineCheckLabelScale { get; }
    internal ConfigEntry<float> MagazineCheckBackgroundOpacity { get; }
    internal ConfigEntry<bool> FaceCensorEnabled { get; }
    internal ConfigEntry<CensorshipMode> CensorshipStyle { get; }
    internal ConfigEntry<float> FaceCensorSize { get; }
    internal ConfigEntry<float> EyeMosaicWidth { get; }
    internal ConfigEntry<float> EyeMosaicHeight { get; }
    internal ConfigEntry<float> EyeMosaicVerticalOffset { get; }
    internal ConfigEntry<float> CensorshipMaximumDistance { get; }
    internal ConfigEntry<float> CensorshipBlockCount { get; }
    internal ConfigEntry<bool> DamageEffectsEnabled { get; }
    internal ConfigEntry<float> LensDamageStrength { get; }

    internal ModConfig(ConfigFile config)
    {
        ModEnabled = BindSwitch(config, "00 - General", "Enabled", true,
            "Turns the entire Bodycam mod on or off, including the camera, HUD and effects. F10 controls this same switch.",
            "00 - Bodycam", "00 - Enabled");
        ToggleBodyCameraKey = BindShortcut(config, "10 - Bodycam", "Toggle Key", KeyCode.F10,
            "Turns the entire Bodycam mod on or off. This uses the same switch as Enabled.",
            "00 - Bodycam", "01 - Toggle Key");

        BodyPositionEnabled = BindSwitch(config, "11 - Bodycam Position", "Enabled", true,
            "Uses the chest-mounted camera position and hip-view roll. Pistol trim, ADS trim and field of view have separate switches.",
            "11 - Bodycam Position", "00 - Enabled");
        CameraSideways = BindRange(config, "11 - Bodycam Position", "Body Offset X", 0f, -0.2f, 0.2f,
            "Moves the weapon in the image horizontally from its centred default. Negative = left. Positive = right.");
        CameraVertical = BindRange(config, "11 - Bodycam Position", "Body Offset Y", 0.1188028f, -0.15f, 0.3f,
            "Moves the camera up or down. Positive = up. Negative = down.");
        CameraForward = BindRange(config, "11 - Bodycam Position", "Body Offset Z", 0.072f, -0.15f, 0.25f,
            "Moves the camera forward or backward. Positive = forward. Negative = backward.");
        BodyRoll = BindRange(config, "11 - Bodycam Position", "Body Roll", 0f, -8f, 8f,
            "Tilts the bodycam while the weapon is below the sights. 0 keeps the horizon level; ADS is unaffected.");

        PistolPositionEnabled = BindSwitch(config, "11.1 - Pistol Position", "Enabled", true,
            "Uses an extra camera trim for sidearms without changing the rifle framing.",
            "11.1 - Pistol Camera", "00 - Pistol Position On");
        PistolOffsetX = BindRange(config, "11.1 - Pistol Position", "Offset X", 0f, -0.15f, 0.15f,
            "Shifts the sidearm picture left or right. Positive values move the camera right.",
            "11.1 - Pistol Camera", "01 - Pistol Offset X");
        PistolOffsetY = BindRange(config, "11.1 - Pistol Position", "Offset Y", 0f, -0.15f, 0.15f,
            "Raises or lowers the sidearm picture. Positive values raise the camera.",
            "11.1 - Pistol Camera", "02 - Pistol Offset Y");
        PistolOffsetZ = BindRange(config, "11.1 - Pistol Position", "Offset Z", 0f, -0.15f, 0.15f,
            "Moves the sidearm picture toward or away from the gun. Positive values move forward.",
            "11.1 - Pistol Camera", "03 - Pistol Offset Z");

        AdsPositionEnabled = BindSwitch(config, "11.5 - ADS Position", "Enabled", true,
            "Applies the camera position adjustments used while aiming. Other camera modules stay active.",
            "11.5 - ADS Position", "00 - Enabled");
        AdsOffsetX = BindRange(config, "11.5 - ADS Position", "ADS Offset X", 0f, -0.2f, 0.2f,
            "Moves the camera sideways only while aiming. Positive = right. Negative = left. Large values can move the sight away from the screen centre.");
        AdsOffsetY = BindRange(config, "11.5 - ADS Position", "ADS Offset Y", 0f, -0.15f, 0.3f,
            "Moves the camera up or down only while aiming. Positive = up. Negative = down. Large values can move the sight away from the screen centre.");
        AdsOffsetZ = BindRange(config, "11.5 - ADS Position", "ADS Offset Z", 0.032f, -0.15f, 0.25f,
            "Moves the camera forward or backward only while aiming. Positive = forward. Negative = backward.");

        WideFieldOfViewEnabled = BindSwitch(config, "11.6 - Field of View", "Enabled", true,
            "Applies the wide bodycam view. The same angle stays active while aiming.",
            "11.6 - Field of View", "00 - Enabled");
        HorizontalFieldOfView = BindRange(config, "11.6 - Field of View", "Horizontal FOV", 120f, 120f, 145f,
            "Horizontal view angle in degrees. Changes take effect immediately.");

        CameraMotionEnabled = BindSwitch(config, "12 - Bodycam Motion", "Enabled", true,
            "Applies camera follow lag, the base walk/run motion and the pitch/yaw shot kick. The separate movement, shot tilt and impact modules keep their own switches.",
            "12 - Bodycam Motion", "00 - Enabled");
        CameraWeight = BindRange(config, "12 - Bodycam Motion", "Camera Weight", 0.8985916f, 0f, 1f,
            "How heavily the camera follows the weapon. Higher = more lag and softer turns. 0 = direct Tarkov turning.");
        MovementIntensity = BindRange(config, "12 - Bodycam Motion", "Movement Intensity", 1.56f, 0f, 2f,
            "Camera movement while walking, running, starting, stopping, and strafing. This also controls the walk and run head bob. 0 = off.");
        ShotReaction = BindRange(config, "12 - Bodycam Motion", "Shot Reaction", 0.71f, 0f, 2f,
            "Camera kick when firing. This does not change weapon recoil. 0 = off.");

        DetailedCameraMotionEnabled = BindSwitch(config, "12.2 - Camera Movement", "Enabled", true,
            "Adds small chest-camera movement tied to steps, standing, and turning.",
            "12.2 - Camera Movement", "00 - Movement On");
        StepNod = BindRange(config, "12.2 - Camera Movement", "Step Pitch", 1f, 0f, 3f,
            "Camera dip and rise with each step. 1 matches the previous setting of 2; 0 turns this part off.",
            "12.2 - Camera Movement", "01 - Step Pitch");
        StepRoll = BindRange(config, "12.2 - Camera Movement", "Alternating Roll", 1f, 0f, 3f,
            "Side-to-side camera tilt between steps. 1 matches the previous setting of 2; 0 turns this part off.",
            "12.2 - Camera Movement", "02 - Step Roll");
        IdleShake = BindRange(config, "12.2 - Camera Movement", "Idle Movement", 1f, 0f, 3f,
            "Subtle camera movement while standing still. 1 matches the previous setting of 2; 0 turns it off.",
            "12.2 - Camera Movement", "03 - Idle Movement");
        TurnRoll = BindRange(config, "12.2 - Camera Movement", "Turning Tilt", 1f, 0f, 3f,
            "Camera tilt while turning. 1 matches the previous setting of 2; 0 turns this part off.",
            "12.2 - Camera Movement", "04 - Turning Tilt");

        SecondaryShotReactionEnabled = BindSwitch(config, "12.3 - Camera Shot Roll", "Enabled", true,
            "Adds a brief sideways camera twist to the existing shot kick.",
            "12.3 - Shot Camera Tilt", "00 - Shot Tilt On");
        SecondaryShotReaction = BindRange(config, "12.3 - Camera Shot Roll", "Strength", 0.4f, 0f, 2f,
            "Controls only the sideways camera twist. Tarkov's weapon recoil is not changed.",
            "12.3 - Shot Camera Tilt", "01 - Shot Tilt Strength");
        CameraImpactsEnabled = BindSwitch(config, "12.3.1 - Camera Impacts", "Enabled", true,
            "Lets confirmed blows and hard landings jolt the chest-mounted view.",
            "12.3.1 - Impact Shake", "00 - Impact Shake On");
        ImpactStrength = BindRange(config, "12.3.1 - Camera Impacts", "Strength", 0.5f, 0f, 2f,
            "Sets how much the picture is knocked around by impacts. Damage and movement are unchanged.",
            "12.3.1 - Impact Shake", "01 - Impact Strength");

        WeaponMotionEnabled = BindSwitch(config, "12.4 - Weapon Movement", "Enabled", true,
            "Moves the visible gun and arms together while the scene is rendered.",
            "12.4 - Weapon Movement", "00 - Weapon Movement On");
        WeaponMotionStrength = BindRange(config, "12.4 - Weapon Movement", "Idle and Walk Motion", 0.45f, 0f, 2f,
            "Adds gentle gun-and-arm sway while standing or moving; the scene camera does not use this slider.",
            "12.4 - Weapon Movement", "01 - Gun and Arm Sway");
        HipFireRaise = BindRange(config, "12.4 - Weapon Movement", "Hip Fire Raise", 0.35f, 0f, 2f,
            "Lifts the visible gun briefly after a shot fired below the sights.",
            "12.4 - Weapon Movement", "02 - Hipfire Lift");
        MuzzleShove = BindRange(config, "12.4 - Weapon Movement", "Muzzle Shove", 0.4f, 0f, 2f,
            "Draws the gun closer to the bodycam when its muzzle comes close to a surface.",
            "12.4 - Weapon Movement", "03 - Near-Wall Pullback");
        WeaponActionCameraEnabled = BindSwitch(config, "12.5 - Weapon Actions", "Enabled", true,
            "Lets the bodycam track the actual hand animation during reloads and checks.",
            "12.5 - Weapon Actions", "00 - Weapon Actions On");
        WeaponActionFollow = BindRange(config, "12.5 - Weapon Actions", "Follow Strength", 0.6f, 0f, 1f,
            "Sets how far the camera follows the working hand and turns toward it during reloads.",
            "12.5 - Weapon Actions", "01 - Reload Follow");
        MagazineLook = BindRange(config, "12.5 - Weapon Actions", "Magazine Look", 0.4f, 0f, 1f,
            "Sets how clearly the camera turns toward the hand during a magazine check.",
            "12.5 - Weapon Actions", "02 - Magazine Check Look");

        const string supportMenu = "13 - FLASHLIGHT AND NIGHTVISION";
        SupportToolsEnabled = BindSwitch(config, "13 - Supporting Tools", "Enabled", true,
            "Enables Night Vision and the bodycam flashlight. Switching this off leaves other camera and HUD modules active.",
            supportMenu, "00 - Enabled");

        // Migrate the former vision-cycle shortcut and remove the retired mode from saved configurations.
        var legacyVisionKey = config.Bind("13 - Low-Light Mode", "Toggle Key", new KeyboardShortcut(KeyCode.F9));
        var legacyLowLight = config.Bind("13 - Low-Light Mode", "Enabled", false);
        ToggleNightVisionKey = config.Bind("13.5 - Night Vision", "Toggle Key", legacyVisionKey.Value,
            new ConfigDescription("Toggles Night Vision on or off while this module is enabled.",
                null, new CategoryAttribute(supportMenu), new DisplayNameAttribute("01 - Night Vision Key")));
        config.Remove(legacyVisionKey.Definition);
        config.Remove(legacyLowLight.Definition);

        ToggleFlashlightKey = BindShortcut(config, "13.6 - Bodycam Flashlight", "Toggle Key", KeyCode.H,
            "Turns the weak, wide bodycam flashlight on or off while this module is enabled.",
            supportMenu, "02 - Flashlight Key");
        NightVisionEnabled = BindSwitch(config, "13.5 - Night Vision", "Enabled", false,
            "Turns the green Night Vision mode on or off.",
            supportMenu, "03 - Night Vision Active");
        NightVisionBrightness = BindRange(config, "13.5 - Night Vision", "Brightness", 1.5f, 0f, 3f,
            "Adjusts Night Vision amplification in dark areas. 0 = green display without amplification, 1 = mild, 3 = strongest. Takes effect immediately.",
            supportMenu, "04 - Night Vision Brightness");

        OverlayEffectsEnabled = BindSwitch(config, "14 - Bodycam Overlay", "Enabled", true,
            "Enables sensor noise, permanent lens smears, damage marks and weather interference. Recording HUD, magazine label and face mosaic have separate switches.",
            "14 - Bodycam Overlay", "00 - Enabled");
        SensorNoiseStrength = BindRange(config, "14 - Bodycam Overlay", "Sensor Noise Strength", 0.1f, 0f, 1f,
            "Amount of fine camera noise. 0 = off.");
        LensEffectsEnabled = BindSwitch(config, "14.1 - Bodycam Lens", "Enabled", true,
            "Enables bodycam distortion, edge vignette, colour separation, motion blur and fixed near-weapon depth of field. Night Vision keeps its own viewing mask.",
            "14.1 - Bodycam Lens", "00 - Enabled");
        FisheyeEffectEnabled = BindSwitch(config, "14.1 - Bodycam Lens", "Fisheye Effect", true,
            "Turns the wide-angle bodycam lens distortion on or off.",
            "14.1 - Bodycam Lens", "01 - Fisheye Effect");
        FisheyeStrength = BindRange(config, "14.1 - Bodycam Lens", "Fisheye Strength", 8.7f, 0f, 30f,
            "Strength of the barrel-shaped wide-angle curve near the screen edges. 0 = off. 30 = very strong bodycam distortion.");
        var retiredCrop = config.Bind("14.1 - Bodycam Lens", "Fisheye Edge Crop", 1.076385f);
        config.Remove(retiredCrop.Definition);
        ChromaticAberrationStrength = BindRange(config, "14.1 - Bodycam Lens", "Chromatic Aberration", 0.15f, 0f, 1f,
            "Amount of color separation near the screen edges. 0 = off.");
        MotionBlurStrength = BindRange(config, "14.1 - Bodycam Lens", "Motion Blur", 0.1544601f, 0f, 1f,
            "Blur during fast camera movement. 0 = off.");
        EdgeVignetteStrength = BindRange(config, "14.1 - Bodycam Lens", "Edge Vignette", 0.17f, 0f, 0.45f,
            "Adds a rounded black lens edge without darkening the image centre. 0 = off.");
        LensSmearStrength = BindRange(config, "14.3 - Lens Surface", "Milky Lens Smear Visibility", 0.1028169f, 0f, 1f,
            "Changes only the visibility of the permanent lens smears. 0% = invisible. 100% = fully visible. No blur or image distortion is added.",
            "14 - Bodycam Overlay", "Lens Smear Visibility");
        RecordingHudEnabled = BindSwitch(config, "14.4 - Recording HUD", "Enabled", true,
            "Shows the REC label, operator information, logo and disconnected screen. Magazine label, lens effects and face mosaic stay independent.",
            "14.4 - Recording HUD", "00 - Enabled");
        OverlayScale = BindRange(config, "14 - Bodycam Overlay", "HUD Scale", 0.71f, 0.6f, 1.6f,
            "Shared size of the recording HUD and magazine-check label. Their Enabled switches control visibility independently.",
            "14.4 - Recording HUD", "HUD Scale");

        RecordingLabelOffsetX = BindRange(config, "14.4 - Recording HUD", "REC Offset X", 50f, -5f, 100f,
            "Moves the REC label sideways. 100 places it at the right edge.");
        RecordingLabelOffsetY = BindRange(config, "14.4 - Recording HUD", "REC Offset Y", 5f, -2f, 100f,
            "Moves the REC label vertically. 100 places it at the bottom edge.");
        RecordingLabelScale = BindRange(config, "14.4 - Recording HUD", "REC Scale", 0.7746479f, 0.5f, 2f,
            "Changes the size of the REC label.");
        RecordingTextOffsetX = BindRange(config, "14.4 - Recording HUD", "Info Text Offset X", -8f, -100f, 5f,
            "Moves the recording text sideways. -100 places it at the left edge.");
        RecordingTextOffsetY = BindRange(config, "14.4 - Recording HUD", "Info Text Offset Y", 1.4f, -2f, 90f,
            "Moves the recording text vertically. Positive = down.");
        RecordingTextScale = BindRange(config, "14.4 - Recording HUD", "Info Text Scale", 1f, 0.5f, 2f,
            "Changes the size of the recording information.");
        SenzeLogoOffsetX = BindRange(config, "14.4 - Recording HUD", "Senze Logo Offset X", -7f, -95f, 5f,
            "Moves the SENVEC symbol sideways. Negative values shift it left.",
            "14.4 - Recording HUD", "SENVEC Symbol X");
        SenzeLogoOffsetY = BindRange(config, "14.4 - Recording HUD", "Senze Logo Offset Y", 1.6f, -1f, 90f,
            "Moves the SENVEC symbol vertically. Positive values shift it down.",
            "14.4 - Recording HUD", "SENVEC Symbol Y");
        SenzeLogoScale = BindRange(config, "14.4 - Recording HUD", "Senze Logo Scale", 1.16f, 0.5f, 2f,
            "Changes the displayed size of the SENVEC symbol.",
            "14.4 - Recording HUD", "SENVEC Symbol Size");

        MagazineCheckLabelEnabled = BindSwitch(config, "14.6 - Magazine Check Label", "Enabled", true,
            "Shows the round count and ammo type beside the magazine during a magazine check. Independent of the recording HUD and overlay effects.",
            "14.6 - Magazine Check Label", "00 - Enabled");
        MagazineCheckLabelOffsetX = BindRange(config, "14.6 - Magazine Check Label", "Offset X", -105f, -400f, 400f,
            "Moves the magazine label sideways. Positive = right. Negative = left.");
        MagazineCheckLabelOffsetY = BindRange(config, "14.6 - Magazine Check Label", "Offset Y", -139f, -300f, 300f,
            "Moves the magazine label vertically. Positive = down. Negative = up.");
        MagazineCheckLabelScale = BindRange(config, "14.6 - Magazine Check Label", "Window Scale", 1.8f, 0.6f, 1.8f,
            "Changes the size of the magazine-check window and its text.");
        MagazineCheckBackgroundOpacity = BindRange(config, "14.6 - Magazine Check Label", "Background Opacity", 0.15f, 0f, 1f,
            "Changes how dark the magazine-check window is. 0 = transparent. 1 = solid.");

        FaceCensorEnabled = BindSwitch(config, "14.7 - Censorship", "Enabled", true,
            "Covers nearby visible faces with a privacy mosaic during normal raid gameplay. Hidden in inventory, looting and menus. Includes corpses.",
            "14.7 - Censorship", "00 - Enabled");
        CensorshipStyle = config.Bind(
            "14.7 - Censorship",
            "Censorship Mode",
            CensorshipMode.EyeMosaicBar,
            "EyeMosaicBar covers only the eyes. FullFaceMosaic keeps the original full-face effect.");
        FaceCensorSize = BindRange(config, "14.7 - Censorship", "Mosaic Size", 1.1f, 0.75f, 1.8f,
            "Changes the overall size of the selected privacy mosaic.");
        EyeMosaicWidth = BindRange(config, "14.7 - Censorship", "Eye Bar Width", 1.1f, 0.7f, 1.8f,
            "Changes the width of the eye mosaic bar. This setting only affects EyeMosaicBar.");
        EyeMosaicHeight = BindRange(config, "14.7 - Censorship", "Eye Bar Height", 1.47f, 0.5f, 1.8f,
            "Changes the height of the eye mosaic bar. This setting only affects EyeMosaicBar.");
        EyeMosaicVerticalOffset = BindRange(config, "14.7 - Censorship", "Eye Bar Vertical Offset", -0.016f, -0.08f, 0.08f,
            "Moves the eye mosaic bar up or down on the head. Positive = up. Negative = down.");
        CensorshipMaximumDistance = BindRange(config, "14.7 - Censorship", "Maximum Distance", 80f, 10f, 120f,
            "Farthest distance in metres at which visible faces are censored.");
        CensorshipBlockCount = BindRange(config, "14.7 - Censorship", "Mosaic Blocks", 10f, 5f, 18f,
            "Pixel blocks across the mosaic at close range. Lower = larger blocks. The block count automatically decreases with distance.");

        DamageEffectsEnabled = BindSwitch(config, "15 - Bodycam Damage Effects", "Enabled", true,
            "Shows up to two neutral faceshield-style impact marks on the bodycam lens after combat hits. Requires this overlay module to be enabled.",
            "14 - Bodycam Overlay", "Damage Marks Enabled");
        LensDamageStrength = BindRange(config, "15 - Bodycam Damage Effects", "Lens Cracks Visibility", 0.05f, 0f, 1f,
            "Changes how visible the two persistent neutral impact marks are. 0 = off.",
            "14 - Bodycam Overlay", "Damage Marks Visibility");
    }

    private static ConfigEntry<float> BindRange(
        ConfigFile config,
        string section,
        string name,
        float defaultValue,
        float minimum,
        float maximum,
        string description,
        string menuSection = null,
        string menuName = null)
    {
        var attributes = menuSection == null
            ? new object[0]
            : new object[] { new CategoryAttribute(menuSection), new DisplayNameAttribute(menuName) };
        return config.Bind(
            section,
            name,
            defaultValue,
            new ConfigDescription(description, new AcceptableValueRange<float>(minimum, maximum), attributes));
    }

    private static ConfigEntry<KeyboardShortcut> BindShortcut(
        ConfigFile config,
        string section,
        string name,
        KeyCode defaultKey,
        string description,
        string menuSection,
        string menuName)
    {
        return config.Bind(section, name, new KeyboardShortcut(defaultKey),
            new ConfigDescription(description, null,
                new CategoryAttribute(menuSection), new DisplayNameAttribute(menuName)));
    }

    private static ConfigEntry<bool> BindSwitch(
        ConfigFile config,
        string section,
        string name,
        bool defaultValue,
        string description,
        string menuSection,
        string menuName)
    {
        return config.Bind(section, name, defaultValue,
            new ConfigDescription(description, null,
                new CategoryAttribute(menuSection), new DisplayNameAttribute(menuName)));
    }
}
