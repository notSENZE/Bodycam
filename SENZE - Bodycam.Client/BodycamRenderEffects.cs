using BepInEx.Configuration;
using BepInEx.Logging;
using RenderStackStructure.Core;
using RenderStackStructure.Data;
using StackProfile = RenderStackStructure.Data.Profile;
using RenderStackStructure.Volumes;
using RenderStackStructure.ImageEffects.FisheyeStructure;
using RenderStackStructure.ImageEffects.VignetteStructure;
using RenderStackStructure.ImageEffects.ChromaticAberrationStructure;
using StackChromaticAberration = RenderStackStructure.ImageEffects.ChromaticAberrationStructure.ChromaticAberration;
using RenderStackStructure.ImageEffects.FilmicNoiseStructure;
using RenderStackStructure.ImageEffects.ColorCorrectionStructure;
using RenderStackStructure.ImageEffects.MotionBlurStructure;
using RenderStackStructure.ImageEffects.DepthOfFieldStructure;
using UnityEngine;

namespace SenzeBodycam;

// A separate player volume keeps the game's scene volumes intact.
internal sealed class BodycamRenderEffects
{
    private readonly ModConfig _settings;
    private readonly ConfigFile _config;
    private readonly ManualLogSource _log;
    private GameObject _owner;
    private RenderStackPlayerVolume _volume;
    private Camera _camera;
    private RenderStackVolumeSystem _system;
    private bool _dirty = true;
    private bool _wasAiming;
    private int _reportFrame = -1;
    private int _reportsRemaining = 12;

    private RenderStack _observedStack;
    private StackProfile _observedProfile;
    private FisheyeProfile _fisheyeProfile;
    private ChromaticAberrationProfile _chromaticProfile;
    private FilmicNoiseProfile _grainProfile;

    private Fisheye _fisheye;
    private FisheyeSettings _originalFisheye;
    private CameraRenderer _lensRenderer;
    private StackChromaticAberration _chromatic;
    private ChromaticAberrationSettings _originalChromatic;
    private VignetteVolumeProperty _vignette;
    private MotionBlurVolumeProperty _motionBlur;
    private FilmGrainVolumeProperty _grain;
    private ColorCorrectionVolumeProperty _color;
    private DepthOfFieldVolumeProperty _depth;

    internal BodycamRenderEffects(ModConfig settings, ConfigFile config, ManualLogSource log)
    {
        _settings = settings;
        _config = config;
        _log = log;
        _config.SettingChanged += OnSettingChanged;
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs args)
    {
        _dirty = true;
    }

    internal void Update(BodyCameraController bodyCamera)
    {
        if (!bodyCamera.ShouldDrawOverlay || bodyCamera.OverlayCamera == null)
        {
            Reset();
            return;
        }

        if (!RenderStackInstance.IsInitialized)
        {
            return;
        }

        var stack = RenderStackInstance.Instance;
        var system = stack?.VolumeSystem;
        var renderer = stack?.FindRenderer(bodyCamera.OverlayCamera);
        if (system == null || renderer == null)
        {
            return;
        }

        if (_owner == null || !GameObjectIdentity.Same(_camera, bodyCamera.OverlayCamera)
            || !GameObjectIdentity.Same(_system, system)
            || !GameObjectIdentity.Same(_lensRenderer, renderer))
        {
            Reset();
            _camera = bodyCamera.OverlayCamera;
            _system = system;
            _lensRenderer = renderer;
            _reportsRemaining = 12;
            CaptureNativeProfiles(stack);
            AttachFisheye(renderer);
            AttachChromaticAberration(renderer);
            AttachGrain(renderer);
            CreateVolume();
        }

        var aiming = bodyCamera.OverlayPlayer?.ProceduralWeaponAnimation?.IsAiming == true;
        if (!_dirty && aiming == _wasAiming)
        {
            if (_reportFrame >= 0 && Time.frameCount >= _reportFrame)
            {
                _reportFrame = -1;
                ReportEffects(stack);
            }
            return;
        }

        _dirty = false;
        _wasAiming = aiming;
        Apply(aiming);
        _reportFrame = Time.frameCount + 3;
    }

    internal void RefreshNativeProfiles()
    {
        if (!RenderStackInstance.IsInitialized)
        {
            _observedStack = null;
            _observedProfile = null;
            return;
        }

        var stack = RenderStackInstance.Instance;
        if (stack == null)
        {
            return;
        }

        if (GameObjectIdentity.Same(_observedStack, stack)
            && GameObjectIdentity.Same(_observedProfile, stack.Profile))
        {
            return;
        }

        _observedStack = stack;
        _observedProfile = stack.Profile;
        CaptureNativeProfiles(stack);
    }

    private void CaptureNativeProfiles(RenderStack stack)
    {
        if (_fisheyeProfile == null)
        {
            _fisheyeProfile = CopyNativeProfile<FisheyeProfile>(stack, "Fisheye");
            if (_fisheyeProfile == null)
            {
                var shader = Shader.Find("Hidden/Fisheye");
                if (shader != null)
                {
                    _fisheyeProfile = ScriptableObject.CreateInstance<FisheyeProfile>();
                    _fisheyeProfile._shader = shader;
                    _fisheyeProfile._intensity = 1f;
                    _fisheyeProfile._strengthX = 0.05f;
                    _fisheyeProfile._strengthY = 0.05f;
                    PrepareOwnedProfile(_fisheyeProfile, "Fisheye");
                }
            }
        }

        if (_chromaticProfile == null)
        {
            _chromaticProfile = CopyNativeProfile<ChromaticAberrationProfile>(stack, "Chromatic Aberration");
            if (_chromaticProfile == null)
            {
                var shader = Shader.Find("Hidden/ChromaticAberration");
                if (shader != null)
                {
                    _chromaticProfile = ScriptableObject.CreateInstance<ChromaticAberrationProfile>();
                    _chromaticProfile._shader = shader;
                    _chromaticProfile._shift = 0.0015f;
                    _chromaticProfile._aniso = 1;
                    _chromaticProfile._simple = false;
                    PrepareOwnedProfile(_chromaticProfile, "Chromatic Aberration");
                }
            }
        }

        if (_grainProfile == null)
        {
            _grainProfile = CopyNativeProfile<FilmicNoiseProfile>(stack, "Filmic Noise");
            if (_grainProfile == null)
            {
                var shader = Shader.Find("Hidden/FilmicNoise");
                if (shader != null)
                {
                    foreach (var texture in Resources.FindObjectsOfTypeAll<Texture2D>())
                    {
                        if (texture != null && texture.name == "PrismGrain")
                        {
                            _grainProfile = ScriptableObject.CreateInstance<FilmicNoiseProfile>();
                            _grainProfile._shader = shader;
                            _grainProfile._texture = texture;
                            _grainProfile._intensity = 0.09f;
                            PrepareOwnedProfile(_grainProfile, "Filmic Noise");
                            break;
                        }
                    }
                }
            }
        }
    }

    private T CopyNativeProfile<T>(RenderStack stack, string profileName) where T : ImageEffectProfileBase
    {
        T source = null;
        if (stack.Profile != null)
        {
            foreach (var profile in stack.Profile._imageEffects)
            {
                var native = profile.TryCast<T>();
                if (native != null)
                {
                    source = native;
                    break;
                }
            }
        }

        // Other loaded game profiles can reference effects absent from the current level.
        if (source == null || source.name != profileName)
        {
            foreach (var profile in Resources.FindObjectsOfTypeAll<T>())
            {
                if (profile == null)
                {
                    continue;
                }

                if (source == null || profile.name == profileName)
                {
                    source = profile;
                }

                if (profile.name == profileName)
                {
                    break;
                }
            }
        }

        if (source == null)
        {
            return null;
        }

        var owned = Object.Instantiate(source);
        PrepareOwnedProfile(owned, profileName);
        return owned;
    }

    private void PrepareOwnedProfile(ImageEffectProfileBase profile, string profileName)
    {
        profile.name = $"Bodycam {profileName}";
        profile.hideFlags = HideFlags.HideAndDontSave;
        profile._isEnabled = false;
        var mainCamera = RenderStackDataContainer.Instance?.FpsCamera;
        if (mainCamera != null)
        {
            var cameras = new Il2CppSystem.Collections.Generic.List<RenderStackStructure.Data.CameraType>();
            cameras.Add(mainCamera);
            profile._cameraPurpose = new CameraPurpose(cameras);
        }
        _log.LogInfo($"Bodycam owns native effect profile: {profileName}.");
    }

    private void AttachFisheye(CameraRenderer renderer)
    {
        _fisheye = renderer.GetImageEffect(typeof(Fisheye))?.TryCast<Fisheye>();
        if (_fisheye != null)
        {
            _originalFisheye = _fisheye.VolumeValue.Baseline;
            return;
        }

        var effect = _fisheyeProfile?.Create(renderer._imageEffects.Context);
        _fisheye = effect?.TryCast<Fisheye>();
        if (_fisheye == null)
        {
            _log.LogWarning("Bodycam native fisheye shader/profile is unavailable.");
            return;
        }

        _originalFisheye = _fisheye.VolumeValue.Baseline;
        _originalFisheye.Enabled = false;
        _fisheye.VolumeValue.Baseline = _originalFisheye;
        renderer.AddImageEffect(effect);
        _log.LogInfo("Bodycam registered the native fisheye effect on the first-person renderer.");
    }

    private void AttachChromaticAberration(CameraRenderer renderer)
    {
        _chromatic = renderer.GetImageEffect(typeof(StackChromaticAberration))?.TryCast<StackChromaticAberration>();
        if (_chromatic != null)
        {
            _originalChromatic = _chromatic.VolumeValue.Baseline;
            return;
        }

        var effect = _chromaticProfile?.Create(renderer._imageEffects.Context);
        _chromatic = effect?.TryCast<StackChromaticAberration>();
        if (_chromatic == null)
        {
            _log.LogWarning("Bodycam native chromatic aberration shader/profile is unavailable.");
            return;
        }

        _originalChromatic = _chromatic.VolumeValue.Baseline;
        _originalChromatic.Enabled = false;
        _chromatic.VolumeValue.Baseline = _originalChromatic;
        renderer.AddImageEffect(effect);
        _log.LogInfo("Bodycam registered the native chromatic aberration effect on the first-person renderer.");
    }

    private void AttachGrain(CameraRenderer renderer)
    {
        if (renderer.GetImageEffect(typeof(FilmicNoise))?.TryCast<FilmicNoise>() != null)
        {
            return;
        }

        var effect = _grainProfile?.Create(renderer._imageEffects.Context);
        var grain = effect?.TryCast<FilmicNoise>();
        if (grain == null)
        {
            _log.LogWarning("Bodycam native filmic noise shader/profile is unavailable.");
            return;
        }

        var baseline = grain.VolumeValue.Baseline;
        baseline.Enabled = false;
        grain.VolumeValue.Baseline = baseline;
        renderer.AddImageEffect(effect);
        _log.LogInfo("Bodycam registered the native filmic noise effect on the first-person renderer.");
    }

    private void CreateVolume()
    {
        _owner = new GameObject("SENZE Bodycam Render Effects");
        _owner.SetActive(false);
        _owner.transform.SetParent(_camera.transform, false);
        _volume = _owner.AddComponent<RenderStackPlayerVolume>();
        _volume.Priority = 100;
        _volume.Weight = 1f;

        _vignette = new VignetteVolumeProperty();
        _motionBlur = new MotionBlurVolumeProperty();
        _grain = new FilmGrainVolumeProperty();
        _color = new ColorCorrectionVolumeProperty();
        _depth = new DepthOfFieldVolumeProperty();

        _volume._properties = new Il2CppSystem.Collections.Generic.List<RenderStackVolumeProperty>();
        _volume._properties.Add(_vignette);
        _volume._properties.Add(_motionBlur);
        _volume._properties.Add(_grain);
        _volume._properties.Add(_color);
        _volume._properties.Add(_depth);

        _volume.NotifyPropertiesChanged();
        Apply(false);
        _owner.SetActive(true);
        if (!_system._playerVolumes.Contains(_volume))
        {
            _system.AddPlayerVolume(_volume);
        }
        _system.InvalidateProperties();
        _system.InvalidateValues();
        _log.LogInfo($"Bodycam RenderStack player volume attached: registered={_system._playerVolumes.Contains(_volume)}.");
        _dirty = true;
    }

    private void Apply(bool aiming)
    {
        var lens = _settings.LensEffectsEnabled.Value;
        var night = _settings.SupportToolsEnabled.Value && _settings.NightVisionEnabled.Value;
        var fisheye = lens && _settings.FisheyeEffectEnabled.Value && _settings.FisheyeStrength.Value > 0f;
        if (_fisheye != null)
        {
            var settings = _originalFisheye;
            if (fisheye)
            {
                settings.Enabled = true;
                settings.Intensity = _settings.FisheyeStrength.Value / 30f;
                settings.StrengthX = 1f;
                settings.StrengthY = 1f;
            }

            _fisheye.VolumeValue.Baseline = settings;
        }

        var edgeStrength = Mathf.Clamp01(_settings.EdgeVignetteStrength.Value / 0.45f);
        var vignette = night || (lens && edgeStrength > 0f);
        // Hidden/Vignette scales the UV radius by intensity before applying the radial fade.
        // The radius at a screen corner is sqrt(0.5), while the edge midpoint is 0.5.
        var innerRadius = night ? 0.30f : Mathf.Lerp(0.70f, 0.48f, edgeStrength);
        var outerRadius = night ? 0.65f : Mathf.Lerp(0.75f, 0.63f, edgeStrength);
        Set(_vignette.Enabled, true, vignette);
        Set(_vignette.Intensity, 1f, vignette);
        Set(_vignette.InnerRadius, innerRadius, vignette);
        Set(_vignette.OuterRadius, outerRadius, vignette);
        Set(_vignette.Color, Color.black, vignette);

        if (_chromatic != null)
        {
            var settings = _originalChromatic;
            if (lens && _settings.ChromaticAberrationStrength.Value > 0f)
            {
                settings.Enabled = true;
                settings.Shift = _settings.ChromaticAberrationStrength.Value * ChromaticAberrationSettings.MaxShift;
            }

            _chromatic.VolumeValue.Baseline = settings;
        }

        var motion = lens && _settings.MotionBlurStrength.Value > 0f;
        Set(_motionBlur.Enabled, true, motion);
        Set(_motionBlur.Amount, _settings.MotionBlurStrength.Value * MotionBlurSettings.MaxAmount, motion);

        const float nightVisionGrain = 0.90f;
        var sensorNoise = _settings.OverlayEffectsEnabled.Value ? _settings.SensorNoiseStrength.Value * 0.55f : 0f;
        var visionNoise = night ? nightVisionGrain : 0f;
        var noise = Mathf.Clamp01(sensorNoise + visionNoise);
        Set(_grain.Enabled, true, noise > 0f);
        Set(_grain.Intensity, noise, noise > 0f);

        var nightVisionBrightness = _settings.NightVisionBrightness.Value;
        var nightVisionExposure = 0.468f * nightVisionBrightness;
        var nightVisionGamma = 1f + 0.455f * nightVisionBrightness;

        Set(_color.Enabled, true, night);
        Set(_color.Contrast, 1f, night);
        Set(_color.Brightness, 0f, night);
        Set(_color.Gamma, nightVisionGamma, night);
        Set(_color.Gain, new Vector4(0f, 0f, 0f, Mathf.Pow(2f, nightVisionExposure) - 1f), night);
        Set(_color.ColorFilter, new Color(0.25f, 1f, 0.2f, 1f), night);
        Set(_color.Saturation, 0f, night);

        var depth = lens && !aiming;
        Set(_depth.Enabled, true, depth);
        Set(_depth.FocusDistance, 8f, depth);
        Set(_depth.NearBlur, true, depth);
        Set(_depth.MaxBlur, 0.05f, depth);

        _volume.NotifyPropertiesChanged();
        _system.InvalidateProperties();
        _volume.NotifyValuesChanged();
        _system.InvalidateValues();
    }

    private void ReportEffects(RenderStack stack)
    {
        if (_reportsRemaining-- <= 0)
        {
            return;
        }

        _log.LogInfo($"Bodycam effect settings: fisheye={_settings.FisheyeEffectEnabled.Value}, "
            + $"intensity={_settings.FisheyeStrength.Value / 30f:F3}, vignette={_vignette.Enabled.Value}/{_vignette.Enabled.Override}, "
            + $"night={_settings.NightVisionEnabled.Value}, nvgBrightness={_settings.NightVisionBrightness.Value:F2}, weight={_volume.Weight:F2}.");

        foreach (var renderer in stack.Renderers)
        {
            var fisheye = renderer.GetImageEffect(typeof(Fisheye))?.TryCast<Fisheye>();
            var vignette = renderer.GetImageEffect(typeof(Vignette))?.TryCast<Vignette>();
            var chromatic = renderer.GetImageEffect(typeof(StackChromaticAberration))?.TryCast<StackChromaticAberration>();
            var grain = renderer.GetImageEffect(typeof(FilmicNoise))?.TryCast<FilmicNoise>();
            var color = renderer.GetImageEffect(typeof(ColorCorrection))?.TryCast<ColorCorrection>();
            var motion = renderer.GetImageEffect(typeof(MotionBlur))?.TryCast<MotionBlur>();
            var depth = renderer.GetImageEffect(typeof(DepthOfField))?.TryCast<DepthOfField>();
            var f = fisheye == null ? "missing" : $"{fisheye.IsEnabled}/{fisheye.VolumeValue._current.Intensity:F3}";
            var v = vignette == null ? "missing" : $"{vignette.IsEnabled}/{vignette.VolumeValue._current.Intensity:F3}/{vignette.VolumeValue._current.InnerRadius:F3}/{vignette.VolumeValue._current.OuterRadius:F3}";
            var c = chromatic == null ? "missing" : $"{chromatic.IsEnabled}/{chromatic.VolumeValue._current.Shift:F3}";
            var g = grain == null ? "missing" : $"{grain.IsEnabled}/{grain.VolumeValue._current.Intensity:F3}";
            var grade = color == null || color.VolumeValue._current == null ? "missing" : $"{color.IsEnabled}/{color.VolumeValue._current.Enabled}/{color.VolumeValue._current.Mode}/{color.VolumeValue._current.Brightness:F3}/{color.VolumeValue._current.Contrast:F3}/{color.VolumeValue._current.Gamma:F3}/{color.VolumeValue._current.Saturation:F3}";
            if (color != null && color.VolumeValue._current != null && color.IsEnabled)
            {
                var gain = ColorCorrectionMath.ToGain(color.VolumeValue._current.Gain);
                grade += $"/gain={gain.x:F3}/{gain.y:F3}/{gain.z:F3}";
            }
            var blur = motion == null ? "missing" : $"{motion.IsEnabled}/{motion.VolumeValue._current.Amount:F3}";
            var dof = depth == null ? "missing" : $"{depth.IsEnabled}/{depth.VolumeValue._current.FocusDistance:F3}/{depth.VolumeValue._current.MaxBlur:F3}";
            _log.LogInfo($"Bodycam renderer {renderer.CameraType}: fisheye={f}, vignette={v}, chromatic={c}, grain={g}, color={grade}, motionBlur={blur}, depth={dof}, effectCount={renderer._imageEffects._imageEffects.Count}.");
        }
    }

    private static void Set<T>(VolumeParameter<T> parameter, T value, bool enabled)
    {
        parameter.Value = value;
        parameter.Override = enabled;
    }

    internal void Reset()
    {
        if (_camera != null && RenderStackInstance.IsInitialized
            && GameObjectIdentity.Same(RenderStackInstance.Instance.FindRenderer(_camera), _lensRenderer))
        {
            if (_fisheye != null)
            {
                _fisheye.VolumeValue.Baseline = _originalFisheye;
            }

            if (_chromatic != null)
            {
                _chromatic.VolumeValue.Baseline = _originalChromatic;
            }
        }

        _fisheye = null;
        _chromatic = null;
        _lensRenderer = null;
        if (_owner != null)
        {
            if (_system != null && RenderStackInstance.IsInitialized
                && GameObjectIdentity.Same(RenderStackInstance.VolumeSystem, _system)
                && _volume != null && _system._playerVolumes.Contains(_volume))
            {
                _system.RemovePlayerVolume(_volume);
                _system.InvalidateProperties();
                _system.InvalidateValues();
            }
            _owner.SetActive(false);
            Object.Destroy(_owner);
        }

        _owner = null;
        _volume = null;
        _camera = null;
        _system = null;
        _dirty = true;
        _reportFrame = -1;
    }

    internal void Dispose()
    {
        _config.SettingChanged -= OnSettingChanged;
        Reset();
    }
}
