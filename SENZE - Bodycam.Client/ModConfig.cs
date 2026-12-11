using System.ComponentModel;
using BepInEx.Configuration;
using UnityEngine;

namespace SenzeBodycam;

internal sealed class ModConfig
{
    internal ConfigEntry<bool> ModEnabled { get; }

    internal ConfigEntry<bool> BodyCameraEnabled { get; }
    internal ConfigEntry<KeyboardShortcut> ToggleBodyCameraKey { get; }
    internal ConfigEntry<float> CameraSideways { get; }
    internal ConfigEntry<float> CameraVertical { get; }
    internal ConfigEntry<float> CameraForward { get; }
    internal ConfigEntry<float> AdsOffsetX { get; }
    internal ConfigEntry<float> AdsOffsetY { get; }
    internal ConfigEntry<float> AdsOffsetZ { get; }
    internal ConfigEntry<bool> WideFieldOfViewEnabled { get; }
    internal ConfigEntry<float> HorizontalFieldOfView { get; }
    internal ConfigEntry<float> CameraWeight { get; }
    internal ConfigEntry<float> MovementIntensity { get; }
    internal ConfigEntry<float> ShotReaction { get; }
    internal ConfigEntry<bool> CameraDeadZoneEnabled { get; }
    internal ConfigEntry<float> CameraDeadZone { get; }
    internal ConfigEntry<bool> PistolPositionEnabled { get; }
    internal ConfigEntry<float> PistolOffsetX { get; }
    internal ConfigEntry<float> PistolOffsetY { get; }
    internal ConfigEntry<float> PistolOffsetZ { get; }
    internal ConfigEntry<bool> HipAimPositionEnabled { get; }
    internal ConfigEntry<float> HipAimUp { get; }
    internal ConfigEntry<float> HipAimSide { get; }
    internal ConfigEntry<float> HipAimRoll { get; }
    internal ConfigEntry<bool> LookDownLimitEnabled { get; }
    internal ConfigEntry<float> LookDownLimit { get; }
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
    internal ConfigEntry<bool> LowLightModeEnabled { get; }
    internal ConfigEntry<KeyboardShortcut> ToggleLowLightModeKey { get; }
    internal ConfigEntry<bool> NightVisionEnabled { get; }
    internal ConfigEntry<KeyboardShortcut> ToggleFlashlightKey { get; }

    internal ConfigEntry<bool> OverlayEnabled { get; }
    internal ConfigEntry<float> SensorNoiseStrength { get; }
    internal ConfigEntry<bool> FisheyeEffectEnabled { get; }
    internal ConfigEntry<float> FisheyeStrength { get; }
    internal ConfigEntry<float> FisheyeEdgeCrop { get; }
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
        ModEnabled = config.Bind(
            "00 - General",
            "Enabled",
            true,
            "Turns the entire mod on or off.");

        BodyCameraEnabled = config.Bind(
            "10 - Bodycam",
            "Enabled",
            true,
            "Turns the bodycam camera on or off. Weapon controls stay unchanged.");
        ToggleBodyCameraKey = config.Bind(
            "10 - Bodycam",
            "Toggle Key",
            new KeyboardShortcut(KeyCode.F10),
            "Press this key to turn the bodycam on or off. The choice is saved.");

        CameraSideways = BindRange(config, "11 - Bodycam Position", "Body Offset X", 0f, -0.2f, 0.2f,
            "Moves the weapon in the image horizontally from its centred default. Negative = left. Positive = right.");
        CameraVertical = BindRange(config, "11 - Bodycam Position", "Body Offset Y", 0.1188028f, -0.15f, 0.3f,
            "Moves the camera up or down. Positive = up. Negative = down.");
        CameraForward = BindRange(config, "11 - Bodycam Position", "Body Offset Z", 0.1175305f, -0.15f, 0.25f,
            "Moves the camera forward or backward. Positive = forward. Negative = backward.");

        AdsOffsetX = BindRange(config, "11.5 - ADS Position", "ADS Offset X", 0f, -0.2f, 0.2f,
            "Moves the camera sideways only while aiming. Positive = right. Negative = left. Large values can move the sight away from the screen centre.");
        AdsOffsetY = BindRange(config, "11.5 - ADS Position", "ADS Offset Y", 0f, -0.15f, 0.3f,
            "Moves the camera up or down only while aiming. Positive = up. Negative = down. Large values can move the sight away from the screen centre.");
        AdsOffsetZ = BindRange(config, "11.5 - ADS Position", "ADS Offset Z", 0.032f, -0.15f, 0.25f,
            "Moves the camera forward or backward only while aiming. Positive = forward. Negative = backward.");

        WideFieldOfViewEnabled = config.Bind(
            "11.6 - Field of View",
            "Enabled",
            true,
            "Applies the wide bodycam view. The same angle stays active while aiming.");
        HorizontalFieldOfView = BindRange(config, "11.6 - Field of View", "Horizontal FOV", 120f, 120f, 145f,
            "Horizontal view angle in degrees. Changes take effect immediately.");

        CameraWeight = BindRange(config, "12 - Bodycam Motion", "Camera Weight", 0.8985916f, 0f, 1f,
            "How heavily the camera follows the weapon. Higher = more lag and softer turns. 0 = direct Tarkov turning.");
        MovementIntensity = BindRange(config, "12 - Bodycam Motion", "Movement Intensity", 1.56f, 0f, 2f,
            "Camera movement while walking, running, starting, stopping, and strafing. This also controls the walk and run head bob. 0 = off.");
        ShotReaction = BindRange(config, "12 - Bodycam Motion", "Shot Reaction", 0.71f, 0f, 2f,
            "Camera kick when firing. This does not change weapon recoil. 0 = off.");

        CameraDeadZoneEnabled = BindSwitch(config, "12.1 - Camera Dead Zone", "00 - Enabled", true,
            "Allows a small amount of head movement before the chest-mounted view starts to turn.",
            "12.1 - SENZE Mount Slack", "00 - Mount Slack On");
        CameraDeadZone = BindRange(config, "12.1 - Camera Dead Zone", "01 - Angle", 2f, 0f, 8f,
            "Degrees of head turn the camera can absorb before it catches up. Higher values allow more separation.",
            "12.1 - SENZE Mount Slack", "01 - Slack Angle");
        LookDownLimitEnabled = BindSwitch(config, "12.1.1 - Look Down Limit", "00 - Enabled", true,
            "Keeps the chest camera from pointing too far toward the floor when looking down.",
            "12.1.1 - SENZE Downward Frame", "00 - Downward Frame On");
        LookDownLimit = BindRange(config, "12.1.1 - Look Down Limit", "01 - Angle", 72f, 45f, 89f,
            "Lowest angle the bodycam may show, measured down from the horizon. Weapon controls are untouched.",
            "12.1.1 - SENZE Downward Frame", "01 - Lowest View Angle");

        PistolPositionEnabled = BindSwitch(config, "11.1 - Pistol Position", "Enabled", true,
            "Uses an extra camera trim for sidearms without changing the rifle framing.",
            "11.1 - SENZE Sidearm Frame", "00 - Sidearm Frame On");
        PistolOffsetX = BindRange(config, "11.1 - Pistol Position", "Offset X", 0f, -0.15f, 0.15f,
            "Shifts the sidearm picture left or right. Positive values move the camera right.",
            "11.1 - SENZE Sidearm Frame", "01 - Sidearm Horizontal");
        PistolOffsetY = BindRange(config, "11.1 - Pistol Position", "Offset Y", 0f, -0.15f, 0.15f,
            "Raises or lowers the sidearm picture. Positive values raise the camera.",
            "11.1 - SENZE Sidearm Frame", "02 - Sidearm Height");
        PistolOffsetZ = BindRange(config, "11.1 - Pistol Position", "Offset Z", 0f, -0.15f, 0.15f,
            "Moves the sidearm picture toward or away from the gun. Positive values move forward.",
            "11.1 - SENZE Sidearm Frame", "03 - Sidearm Depth");
        HipAimPositionEnabled = BindSwitch(config, "11.2 - Hip Aim", "Enabled", true,
            "Applies a separate frame while the weapon is held below the sights.",
            "11.2 - SENZE Unscoped Frame", "00 - Unscoped Frame On");
        HipAimUp = BindRange(config, "11.2 - Hip Aim", "Up", 0f, -0.1f, 0.1f,
            "Fine-tunes the camera height outside ADS. Positive values raise the view.",
            "11.2 - SENZE Unscoped Frame", "01 - Unscoped Height");
        HipAimSide = BindRange(config, "11.2 - Hip Aim", "Side", 0f, -0.1f, 0.1f,
            "Fine-tunes the camera side outside ADS. Positive values shift right.",
            "11.2 - SENZE Unscoped Frame", "02 - Unscoped Side");
        HipAimRoll = BindRange(config, "11.2 - Hip Aim", "Roll", 0f, -8f, 8f,
            "Tilts the chest view outside ADS; zero keeps the horizon level.",
            "11.2 - SENZE Unscoped Frame", "03 - Unscoped Tilt");

        DetailedCameraMotionEnabled = BindSwitch(config, "12.2 - Camera Movement", "Enabled", true,
            "Adds small chest-camera movement tied to steps, standing, and turning.",
            "12.2 - SENZE Body Stride", "00 - Body Stride On");
        StepNod = BindRange(config, "12.2 - Camera Movement", "Step Nod", 0.35f, 0f, 2f,
            "Sets how strongly the view dips and rises with footfalls. Zero removes this extra motion.",
            "12.2 - SENZE Body Stride", "01 - Stride Pitch");
        StepRoll = BindRange(config, "12.2 - Camera Movement", "Step Roll", 0.25f, 0f, 2f,
            "Sets the side-to-side tilt as weight shifts between feet.",
            "12.2 - SENZE Body Stride", "02 - Alternating Tilt");
        IdleShake = BindRange(config, "12.2 - Camera Movement", "Idle Shake", 0.18f, 0f, 2f,
            "Adds slight motion to the chest view while standing still.",
            "12.2 - SENZE Body Stride", "03 - Standing Drift");
        TurnRoll = BindRange(config, "12.2 - Camera Movement", "Turn Roll", 0.35f, 0f, 2f,
            "Banks the camera as the operator changes direction.",
            "12.2 - SENZE Body Stride", "04 - Turning Bank");

        SecondaryShotReactionEnabled = BindSwitch(config, "12.3 - Camera Shot Roll", "Enabled", true,
            "Adds a brief sideways camera twist to the existing shot kick.",
            "12.3 - SENZE Shot Twist", "00 - Shot Twist On");
        SecondaryShotReaction = BindRange(config, "12.3 - Camera Shot Roll", "Strength", 0.4f, 0f, 2f,
            "Controls only the sideways camera twist. Tarkov's weapon recoil is not changed.",
            "12.3 - SENZE Shot Twist", "01 - Twist Amount");
        CameraImpactsEnabled = BindSwitch(config, "12.3.1 - Camera Impacts", "Enabled", true,
            "Lets confirmed blows and hard landings jolt the chest-mounted view.",
            "12.3.1 - SENZE Shock Response", "00 - Shock Response On");
        ImpactStrength = BindRange(config, "12.3.1 - Camera Impacts", "Strength", 0.5f, 0f, 2f,
            "Sets how much the picture is knocked around by impacts. Damage and movement are unchanged.",
            "12.3.1 - SENZE Shock Response", "01 - Shock Amount");

        WeaponMotionEnabled = BindSwitch(config, "12.4 - Weapon Movement", "Enabled", true,
            "Moves the visible gun and arms together while the scene is rendered.",
            "12.4 - SENZE Handheld Motion", "00 - Handheld Motion On");
        WeaponMotionStrength = BindRange(config, "12.4 - Weapon Movement", "Idle and Walk Motion", 0.45f, 0f, 2f,
            "Adds gentle gun-and-arm sway while standing or moving; the scene camera does not use this slider.",
            "12.4 - SENZE Handheld Motion", "01 - Gun and Arm Sway");
        HipFireRaise = BindRange(config, "12.4 - Weapon Movement", "Hip Fire Raise", 0.35f, 0f, 2f,
            "Lifts the visible gun briefly after a shot fired below the sights.",
            "12.4 - SENZE Handheld Motion", "02 - Hipfire Lift");
        MuzzleShove = BindRange(config, "12.4 - Weapon Movement", "Muzzle Shove", 0.4f, 0f, 2f,
            "Draws the gun closer to the bodycam when its muzzle comes close to a surface.",
            "12.4 - SENZE Handheld Motion", "03 - Near-Wall Pullback");
        WeaponActionCameraEnabled = BindSwitch(config, "12.5 - Weapon Actions", "Enabled", true,
            "Lets the bodycam track the actual hand animation during reloads and checks.",
            "12.5 - SENZE Action Framing", "00 - Action Framing On");
        WeaponActionFollow = BindRange(config, "12.5 - Weapon Actions", "Follow Strength", 0.6f, 0f, 1f,
            "Sets how far the camera follows the working hand and turns toward it during reloads.",
            "12.5 - SENZE Action Framing", "01 - Hand Follow");
        MagazineLook = BindRange(config, "12.5 - Weapon Actions", "Magazine Look", 0.4f, 0f, 1f,
            "Sets how clearly the camera turns toward the hand during a magazine check.",
            "12.5 - SENZE Action Framing", "02 - Magazine Focus");

        LowLightModeEnabled = config.Bind(
            "13 - Low-Light Mode",
            "Enabled",
            false,
            "Brightens dark scenes like a digital bodycam sensor. F9 cycles Off, Low-Light and Night Vision.");
        ToggleLowLightModeKey = config.Bind(
            "13 - Low-Light Mode",
            "Toggle Key",
            new KeyboardShortcut(KeyCode.F9),
            "Cycles Off, Low-Light and Night Vision. The choice is saved.");
        NightVisionEnabled = config.Bind(
            "13.5 - Night Vision",
            "Enabled",
            false,
            "Shows a green, grainy night-vision image. F9 cycles the vision modes.");
        ToggleFlashlightKey = config.Bind(
            "13.6 - Bodycam Flashlight",
            "Toggle Key",
            new KeyboardShortcut(KeyCode.H),
            "Turns the weak, wide bodycam flashlight on or off during a raid.");

        OverlayEnabled = config.Bind(
            "14 - Bodycam Overlay",
            "Enabled",
            true,
            "Shows the REC label, operator information and Senze logo.");
        SensorNoiseStrength = BindRange(config, "14 - Bodycam Overlay", "Sensor Noise Strength", 0.25f, 0f, 1f,
            "Amount of fine camera noise. 0 = off.");
        FisheyeEffectEnabled = config.Bind(
            "14.1 - Bodycam Lens",
            "Fisheye Effect",
            true,
            "Turns the wide-angle bodycam lens distortion on or off.");
        FisheyeStrength = BindRange(config, "14.1 - Bodycam Lens", "Fisheye Strength", 24.22535f, 0f, 30f,
            "Strength of the barrel-shaped wide-angle curve near the screen edges. 0 = off. 30 = very strong bodycam distortion.");
        FisheyeEdgeCrop = BindRange(config, "14.1 - Bodycam Lens", "Fisheye Edge Crop", 1.076385f, 1f, 1.25f,
            "Slightly zooms the image to hide stretched outer edges.");
        ChromaticAberrationStrength = BindRange(config, "14.1 - Bodycam Lens", "Chromatic Aberration", 0.2f, 0f, 1f,
            "Amount of color separation near the screen edges. 0 = off.");
        MotionBlurStrength = BindRange(config, "14.1 - Bodycam Lens", "Motion Blur", 0.1544601f, 0f, 1f,
            "Blur during fast camera movement. 0 = off.");
        EdgeVignetteStrength = BindRange(config, "14.1 - Bodycam Lens", "Edge Vignette", 0.29f, 0f, 0.45f,
            "Adds a rounded black lens edge without darkening the image centre. 0 = off.");
        LensSmearStrength = BindRange(config, "14.3 - Lens Surface", "Milky Lens Smear Visibility", 0.1028169f, 0f, 1f,
            "Changes only the visibility of the permanent lens smears. 0% = invisible. 100% = fully visible. No blur or image distortion is added.");
        OverlayScale = BindRange(config, "14 - Bodycam Overlay", "HUD Scale", 0.7230048f, 0.6f, 1.6f,
            "Size of all bodycam HUD elements.");

        RecordingLabelOffsetX = BindRange(config, "14.4 - Recording HUD", "REC Offset X", 51f, -5f, 100f,
            "Moves the REC label sideways. 100 places it at the right edge.");
        RecordingLabelOffsetY = BindRange(config, "14.4 - Recording HUD", "REC Offset Y", 5f, -2f, 100f,
            "Moves the REC label vertically. 100 places it at the bottom edge.");
        RecordingLabelScale = BindRange(config, "14.4 - Recording HUD", "REC Scale", 1f, 0.5f, 2f,
            "Changes the size of the REC label.");
        RecordingTextOffsetX = BindRange(config, "14.4 - Recording HUD", "Info Text Offset X", -7f, -100f, 5f,
            "Moves the recording text sideways. -100 places it at the left edge.");
        RecordingTextOffsetY = BindRange(config, "14.4 - Recording HUD", "Info Text Offset Y", 1.7f, -2f, 90f,
            "Moves the recording text vertically. Positive = down.");
        RecordingTextScale = BindRange(config, "14.4 - Recording HUD", "Info Text Scale", 1f, 0.5f, 2f,
            "Changes the size of the recording information.");
        SenzeLogoOffsetX = BindRange(config, "14.4 - Recording HUD", "Senze Logo Offset X", -5.061033f, -95f, 5f,
            "Moves the SENVEC symbol sideways. Negative values shift it left.",
            "14.4 - Recording HUD", "SENVEC Symbol X");
        SenzeLogoOffsetY = BindRange(config, "14.4 - Recording HUD", "Senze Logo Offset Y", 1.6f, -1f, 90f,
            "Moves the SENVEC symbol vertically. Positive values shift it down.",
            "14.4 - Recording HUD", "SENVEC Symbol Y");
        SenzeLogoScale = BindRange(config, "14.4 - Recording HUD", "Senze Logo Scale", 1f, 0.5f, 2f,
            "Changes the displayed size of the SENVEC symbol.",
            "14.4 - Recording HUD", "SENVEC Symbol Size");

        MagazineCheckLabelEnabled = config.Bind(
            "14.6 - Magazine Check Label",
            "Enabled",
            true,
            "Shows the round count and ammo type beside the magazine during a magazine check.");
        MagazineCheckLabelOffsetX = BindRange(config, "14.6 - Magazine Check Label", "Offset X", -105f, -400f, 400f,
            "Moves the magazine label sideways. Positive = right. Negative = left.");
        MagazineCheckLabelOffsetY = BindRange(config, "14.6 - Magazine Check Label", "Offset Y", -139f, -300f, 300f,
            "Moves the magazine label vertically. Positive = down. Negative = up.");
        MagazineCheckLabelScale = BindRange(config, "14.6 - Magazine Check Label", "Window Scale", 1.6f, 0.6f, 1.8f,
            "Changes the size of the magazine-check window and its text.");
        MagazineCheckBackgroundOpacity = BindRange(config, "14.6 - Magazine Check Label", "Background Opacity", 0.04863853f, 0f, 1f,
            "Changes how dark the magazine-check window is. 0 = transparent. 1 = solid.");

        FaceCensorEnabled = config.Bind(
            "14.7 - Censorship",
            "Enabled",
            true,
            "Covers nearby visible faces with a privacy mosaic during normal raid gameplay. Hidden in inventory, looting and menus. Includes corpses.");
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

        DamageEffectsEnabled = config.Bind(
            "15 - Bodycam Damage Effects",
            "Enabled",
            true,
            "Shows up to two neutral faceshield-style impact marks on the bodycam lens after combat hits.");
        LensDamageStrength = BindRange(config, "15 - Bodycam Damage Effects", "Lens Cracks Visibility", 0.1025821f, 0f, 1f,
            "Changes how visible the two persistent neutral impact marks are. 0 = off.");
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
