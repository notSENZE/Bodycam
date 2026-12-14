using BepInEx.Logging;
using EFT;
using EFT.Animations;
using EFT.CameraControl;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using PostProcessChromaticAberration = UnityEngine.Rendering.PostProcessing.ChromaticAberration;

namespace SenzeBodycam;

internal sealed class BodyCameraController
{
    private const float LowLightGain = 2.49f;
    private const float LowLightNoise = 0.7f;
    private const float NightVisionGain = 2.6f;
    private const float NightVisionNoise = 0.65f;
    private const float CenteredBodyMountOffsetX = 0.1291221f;
    private const float SmallTurnDampingRange = 2f;
    private const float FlashlightIntensity = 0.3f;
    private const float FlashlightRange = 25f;
    private const float FlashlightBeamAngle = 75f;

    private static readonly AccessTools.FieldRef<ProceduralWeaponAnimation, float> AimingWeightRef =
        AccessTools.FieldRefAccess<ProceduralWeaponAnimation, float>("_aimingWeight");

    private readonly ModConfig _settings;
    private readonly ManualLogSource _logger;
    private Player _player;
    private Camera _camera;
    private CameraLodBiasController _cameraLodBias;
    private float _nativeFieldOfView;
    private bool _fieldOfViewOverridden;
    private Light _flashlight;
    private bool _flashlightEnabled;
    private Quaternion _followRotation;
    private Vector3 _followAngularVelocity;
    private bool _hasFollowRotation;
    private float _activationBlend;
    private Quaternion _viewRotationCorrection = Quaternion.identity;
    private bool _hasViewRotationCorrection;
    private float _movementNoiseTime;
    private float _gaitPhase;
    private Vector3 _movementPosition;
    private Vector3 _movementRotation;
    private Vector3 _detailedMovementRotation;
    private Vector3 _stabilizedMountOffset;
    private bool _hasStabilizedMountPosition;
    private bool _bodyPositionWasEnabled;
    private bool _pistolPositionWasEnabled;
    private Vector3 _inertiaPosition;
    private Vector3 _inertiaPositionVelocity;
    private Vector3 _inertiaRotation;
    private Vector3 _inertiaRotationVelocity;
    private Vector3 _smoothedLocalVelocity;
    private Vector3 _previousSmoothedLocalVelocity;
    private bool _hasInertiaSample;
    private Vector3 _shotRotation;
    private Vector3 _shotRotationVelocity;
    private Vector3 _impactRotation;
    private Vector3 _impactRotationVelocity;
    private float _turnRoll;
    private Quaternion _previousViewRotation;
    private bool _hasPreviousViewRotation;
    private object _currentWeaponOperation;
    private Vector3 _weaponActionStartPosition;
    private Vector3 _weaponActionStartHandPosition;
    private Vector3 _weaponActionOffset;
    private Quaternion _actionFocusRotation = Quaternion.identity;
    private Transform _visualWeaponRoot;
    private Vector3 _appliedWeaponOffset;
    private Quaternion _appliedWeaponRotation = Quaternion.identity;
    private Vector3 _weaponPositionAfterApply;
    private Quaternion _weaponRotationAfterApply;
    private readonly Transform[] _visualShoulders = new Transform[2];
    private readonly Vector3[] _shoulderPositionsBeforeRender = new Vector3[2];
    private readonly Quaternion[] _shoulderRotationsBeforeRender = new Quaternion[2];
    private BodycamWeaponRenderHook _weaponRenderHook;
    private Vector3 _visualWeaponOffset;
    private Vector3 _visualWeaponRotation;
    private Vector3 _visualWeaponOffsetVelocity;
    private Vector3 _visualWeaponRotationVelocity;
    private float _visualWeaponPhase;
    private float _hipFireLift;
    private int _lastWeaponMotionFrame = -1;
    private int _lastCameraFrame = -100;
    private Ray _interactionRay;
    private int _interactionRayFrame = -100;
    private bool _interactionCastPending;
    private Vignette _vignette;
    private bool _vignetteWasActive;
    private bool _vignetteWasEnabled;
    private VignetteMode _vignetteMode;
    private Color _vignetteColor;
    private Vector2 _vignetteCenter;
    private float _vignetteIntensity;
    private float _vignetteSmoothness;
    private float _vignetteRoundness;
    private bool _vignetteRounded;
    private Texture _vignetteMask;
    private float _vignetteOpacity;
    private LensDistortion _lensDistortion;
    private bool _lensDistortionWasActive;
    private bool _lensDistortionWasEnabled;
    private float _lensDistortionIntensity;
    private float _lensDistortionCenterX;
    private float _lensDistortionCenterY;
    private float _lensDistortionIntensityX;
    private float _lensDistortionIntensityY;
    private float _lensDistortionScale;
    private PostProcessChromaticAberration _chromaticAberration;
    private bool _chromaticAberrationWasActive;
    private bool _chromaticAberrationWasEnabled;
    private float _chromaticAberrationIntensity;
    private bool _chromaticAberrationFastMode;
    private DepthOfField _depthOfField;
    private bool _depthOfFieldWasActive;
    private bool _depthOfFieldWasEnabled;
    private float _depthOfFieldFocusDistance;
    private float _depthOfFieldAperture;
    private float _depthOfFieldFocalLength;
    private KernelSize _depthOfFieldKernelSize;
    private MotionBlur _motionBlur;
    private bool _motionBlurWasActive;
    private bool _motionBlurWasEnabled;
    private float _motionBlurShutterAngle;
    private int _motionBlurSampleCount;
    private Grain _grain;
    private bool _grainWasActive;
    private bool _grainWasEnabled;
    private bool _grainColored;
    private float _grainIntensity;
    private float _grainSize;
    private float _grainLuminanceContribution;
    private ColorGrading _colorGrading;
    private bool _colorGradingWasActive;
    private bool _colorGradingWasEnabled;
    private float _colorGradingPostExposure;
    private float _colorGradingSaturation;
    private float _colorGradingContrast;
    private Vector4 _colorGradingGamma;
    private Color _colorGradingColorFilter;

    internal Player OverlayPlayer => _player;

    internal Camera OverlayCamera => _camera;

    private bool NightVisionActive => _settings.SupportToolsEnabled.Value && _settings.NightVisionEnabled.Value;

    private bool LowLightActive => _settings.SupportToolsEnabled.Value && _settings.LowLightModeEnabled.Value;

    internal bool IsActiveFor(Player player)
    {
        return player != null
            && ReferenceEquals(player, _player)
            && player.PointOfView == EPointOfView.FirstPerson
            && _settings.ModEnabled.Value
            && Time.frameCount - _lastCameraFrame <= 2;
    }

    internal bool ShouldDrawOverlay =>
        _settings.ModEnabled.Value
        && _player != null
        && _player.PointOfView == EPointOfView.FirstPerson
        && Time.frameCount - _lastCameraFrame <= 2;

    internal BodyCameraController(ModConfig settings, ManualLogSource logger)
    {
        _settings = settings;
        _logger = logger;
    }

    internal void UpdateInput()
    {
        if (ShortcutInput.IsDown(_settings.ToggleBodyCameraKey.Value))
        {
            _settings.ModEnabled.Value = !_settings.ModEnabled.Value;
            _logger.LogInfo($"Bodycam {(_settings.ModEnabled.Value ? "enabled" : "disabled")}.");
        }

        if (!_settings.ModEnabled.Value)
        {
            return;
        }

        if (_settings.SupportToolsEnabled.Value && ShortcutInput.IsDown(_settings.ToggleLowLightModeKey.Value))
        {
            if (_settings.NightVisionEnabled.Value)
            {
                _settings.NightVisionEnabled.Value = false;
                _settings.LowLightModeEnabled.Value = false;
                _logger.LogInfo("Vision mode: Off.");
            }
            else if (_settings.LowLightModeEnabled.Value)
            {
                _settings.LowLightModeEnabled.Value = false;
                _settings.NightVisionEnabled.Value = true;
                _logger.LogInfo("Vision mode: Night Vision.");
            }
            else
            {
                _settings.LowLightModeEnabled.Value = true;
                _settings.NightVisionEnabled.Value = false;
                _logger.LogInfo("Vision mode: Low-Light.");
            }
        }

        if (ShouldDrawOverlay && _settings.SupportToolsEnabled.Value
            && ShortcutInput.IsDown(_settings.ToggleFlashlightKey.Value))
        {
            _flashlightEnabled = !_flashlightEnabled;
            _logger.LogInfo($"Bodycam flashlight {(_flashlightEnabled ? "enabled" : "disabled")}.");
        }
    }

    internal void RefreshActiveView()
    {
        if (!_settings.SupportToolsEnabled.Value)
        {
            DisableFlashlight();
        }

        if (_player != null
            && (!_settings.ModEnabled.Value
                || _player.PointOfView != EPointOfView.FirstPerson))
        {
            Reset();
        }
    }

    internal void Apply(PlayerCameraController cameraController)
    {
        var player = cameraController?.Player;
        var camera = cameraController?.Camera;
        var active = _settings.ModEnabled.Value;
        if (player == null
            || camera == null
            || !player.IsYourPlayer
            || player.PointOfView != EPointOfView.FirstPerson
            || !active)
        {
            if (_player != null)
            {
                Reset();
            }
            return;
        }

        if (!ReferenceEquals(_player, player) || !ReferenceEquals(_camera, camera))
        {
            BeginTracking(player, camera, cameraController.CameraManager);
        }
        _lastCameraFrame = Time.frameCount;
        var nativeFov = cameraController.CameraManager?.Fov ?? 0f;
        if (nativeFov > 1f && nativeFov < 179f)
        {
            _nativeFieldOfView = nativeFov;
        }
        if (!_settings.WideFieldOfViewEnabled.Value)
        {
            RestoreFieldOfView();
        }

        var deltaTime = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
        if (deltaTime <= 0f)
        {
            return;
        }

        var cameraTransform = camera.transform;
        var basePosition = cameraTransform.position;
        var baseRotation = cameraTransform.rotation;

        var ribcage = player.PlayerBones?.Ribcage?.Original;
        if (ribcage == null)
        {
            DisableFlashlight();
            RestoreFieldOfView();
            return;
        }

        var nativeAdsBlend = GetNativeAdsBlend(player.ProceduralWeaponAnimation);
        _activationBlend = ExpLerp(_activationBlend, 1f, 10f, deltaTime);

        var effectiveAdsBlend = nativeAdsBlend;

        if (!_hasFollowRotation)
        {
            _followRotation = baseRotation;
            _hasFollowRotation = true;
        }

        UpdateRotationSpring(baseRotation, deltaTime);

        var velocity = player.MovementContext.Velocity;
        UpdateMovement(baseRotation, velocity, deltaTime);
        UpdateMotionInertia(baseRotation, velocity, deltaTime);
        UpdateShotKick(deltaTime);
        UpdateTurnRoll(baseRotation, deltaTime);
        UpdateWeaponAction(player, basePosition, baseRotation, deltaTime);

        var bodyForward = Vector3.ProjectOnPlane(player.Transform.forward, Vector3.up);
        if (bodyForward.sqrMagnitude < 0.001f)
        {
            bodyForward = Vector3.ProjectOnPlane(baseRotation * Vector3.forward, Vector3.up);
        }
        bodyForward.Normalize();

        var bodyRight = Vector3.Cross(Vector3.up, bodyForward).normalized;
        var animatedBodyPosition = basePosition;
        if (_settings.BodyPositionEnabled.Value)
        {
            animatedBodyPosition = ribcage.position
                + bodyRight * (CenteredBodyMountOffsetX - _settings.CameraSideways.Value)
                + Vector3.up * _settings.CameraVertical.Value
                + bodyForward * _settings.CameraForward.Value;
        }
        var firearm = player.HandsController as Player.FirearmController;
        if (_settings.PistolPositionEnabled.Value && firearm?.Item?.WeapClass == "pistol")
        {
            animatedBodyPosition += bodyRight * _settings.PistolOffsetX.Value
                + Vector3.up * _settings.PistolOffsetY.Value
                + bodyForward * _settings.PistolOffsetZ.Value;
        }
        if (_bodyPositionWasEnabled != _settings.BodyPositionEnabled.Value
            || _pistolPositionWasEnabled != _settings.PistolPositionEnabled.Value)
        {
            _hasStabilizedMountPosition = false;
            _bodyPositionWasEnabled = _settings.BodyPositionEnabled.Value;
            _pistolPositionWasEnabled = _settings.PistolPositionEnabled.Value;
        }
        var bodyPosition = GetStabilizedMountPosition(
            player,
            basePosition,
            animatedBodyPosition,
            velocity,
            deltaTime);
        var positionBeforeActivation = Vector3.Lerp(bodyPosition, basePosition, effectiveAdsBlend);
        var adsOffset = Vector3.zero;
        if (_settings.AdsPositionEnabled.Value)
        {
            adsOffset = new Vector3(
                _settings.AdsOffsetX.Value,
                _settings.AdsOffsetY.Value,
                _settings.AdsOffsetZ.Value) * nativeAdsBlend;
        }
        var movementPosition = _settings.CameraMotionEnabled.Value
            ? _movementPosition + _inertiaPosition : Vector3.zero;
        positionBeforeActivation += baseRotation * (movementPosition + adsOffset);
        if (_settings.WeaponActionCameraEnabled.Value)
        {
            positionBeforeActivation += _weaponActionOffset;
        }
        cameraTransform.position = Vector3.Lerp(basePosition, positionBeforeActivation, _activationBlend);

        var bodyRotation = _followRotation;
        var localRotation = Vector3.zero;
        if (_settings.CameraMotionEnabled.Value)
        {
            localRotation += _movementRotation + _inertiaRotation
                + new Vector3(_shotRotation.x, _shotRotation.y, 0f);
        }
        if (_settings.DetailedCameraMotionEnabled.Value)
        {
            localRotation += _detailedMovementRotation;
            localRotation.z += _turnRoll;
        }
        if (_settings.SecondaryShotReactionEnabled.Value)
        {
            localRotation.z += _shotRotation.z;
        }
        if (_settings.CameraImpactsEnabled.Value)
        {
            localRotation += _impactRotation;
        }
        if (_settings.BodyPositionEnabled.Value)
        {
            localRotation.z += _settings.BodyRoll.Value * (1f - nativeAdsBlend);
        }
        var bodyCameraRotation = bodyRotation * Quaternion.Euler(localRotation);
        if (_settings.WeaponActionCameraEnabled.Value)
        {
            bodyCameraRotation *= _actionFocusRotation;
        }
        var finalRotation = Quaternion.Slerp(baseRotation, bodyCameraRotation, _activationBlend);
        cameraTransform.rotation = finalRotation;
        ApplyFieldOfView();
        UpdateFlashlight();
        _viewRotationCorrection = finalRotation * Quaternion.Inverse(baseRotation);
        _hasViewRotationCorrection = true;

        var centreRay = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        _interactionRay = new Ray(
            cameraTransform.position - centreRay.direction * EFTHardSettings.Instance.BEHIND_CAST,
            centreRay.direction);
        _interactionRayFrame = Time.frameCount;
        if (_interactionCastPending)
        {
            _interactionCastPending = false;
            player.InteractionRaycast();
        }
    }

    internal void AddShotKick(Player player)
    {
        if (player == null
            || !ReferenceEquals(player, _player)
            || !_settings.ModEnabled.Value)
        {
            return;
        }

        var strength = _settings.CameraMotionEnabled.Value ? _settings.ShotReaction.Value : 0f;
        var yaw = Random.Range(-0.1971831f, 0.1971831f) * strength;
        _shotRotation += new Vector3(-0.308169f * strength, yaw, 0f);
        _shotRotation.x = Mathf.Clamp(_shotRotation.x, -4f, 0f);
        _shotRotation.y = Mathf.Clamp(_shotRotation.y, -2f, 2f);
        if (_settings.SecondaryShotReactionEnabled.Value)
        {
            _shotRotation.z += Random.Range(-0.45f, 0.45f)
                * _settings.SecondaryShotReaction.Value;
            _shotRotation.z = Mathf.Clamp(_shotRotation.z, -3f, 3f);
        }
        if (GetNativeAdsBlend(player.ProceduralWeaponAnimation) < 0.2f)
        {
            _hipFireLift = Mathf.Min(1f, _hipFireLift + 0.65f);
        }
    }

    internal void ApplyWeaponVisualForRender()
    {
        RestoreWeaponVisual();
        var player = _player;
        if (!IsActiveFor(player) || !_settings.WeaponMotionEnabled.Value)
        {
            RestoreWeaponVisual();
            return;
        }

        var animation = player.ProceduralWeaponAnimation;
        var root = animation?.HandsContainer?.WeaponRootAnim;
        var shoulders = player.PlayerBones?.Shoulders;
        if (root == null || player.HandsController is not Player.FirearmController firearm)
        {
            RestoreWeaponVisual();
            return;
        }
        if (shoulders == null || shoulders.Length < 2 || shoulders[0] == null || shoulders[1] == null)
        {
            return;
        }
        if (_camera.transform.IsChildOf(shoulders[0]) || _camera.transform.IsChildOf(shoulders[1]))
        {
            return;
        }

        var deltaTime = Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
        if (deltaTime <= 0f)
        {
            return;
        }

        if (_lastWeaponMotionFrame != Time.frameCount)
        {
            _lastWeaponMotionFrame = Time.frameCount;
            var velocity = player.MovementContext.Velocity;
            var horizontalSpeed = Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude;
            var walkAmount = Mathf.Clamp01(horizontalSpeed / 4f);
            var adsAmount = GetNativeAdsBlend(animation);
            var action = firearm.CurrentOperation;
            var actionAmount = action is Player.FirearmController.BaseReloadOperation
                || action is Player.FirearmController.RechamberOperation
                || action is Player.FirearmController.UtilityOperation ? 0.35f : 1f;
            var motion = _settings.WeaponMotionStrength.Value * Mathf.Lerp(1f, 0.35f, adsAmount) * actionAmount;
            _visualWeaponPhase += deltaTime * (1.2f + horizontalSpeed * 1.8f);

            var targetOffset = new Vector3(
                Mathf.Sin(_visualWeaponPhase) * (0.001f + walkAmount * 0.004f) * motion,
                Mathf.Cos(_visualWeaponPhase * 2f) * (0.001f + walkAmount * 0.003f) * motion,
                0f);
            var targetRotation = new Vector3(
                Mathf.Sin(_visualWeaponPhase * 2f) * walkAmount * 0.3f * motion,
                Mathf.Sin(_visualWeaponPhase) * walkAmount * 0.25f * motion,
                Mathf.Cos(_visualWeaponPhase) * (0.1f + walkAmount * 0.5f) * motion);

            _hipFireLift = Mathf.MoveTowards(_hipFireLift, 0f, deltaTime * 2.5f);
            targetOffset.y += _hipFireLift * 0.012f * _settings.HipFireRaise.Value;
            targetRotation.x -= _hipFireLift * 1.3f * _settings.HipFireRaise.Value;

            var fireport = firearm.CurrentFireport?.Original;
            if (fireport != null && _settings.MuzzleShove.Value > 0f
                && Physics.Raycast(fireport.position, fireport.forward, out var hit, 0.65f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(player.Transform.Original))
            {
                var proximity = 1f - hit.distance / 0.65f;
                targetOffset.z -= proximity * 0.04f * _settings.MuzzleShove.Value;
                targetRotation.x += proximity * 2f * _settings.MuzzleShove.Value;
            }

            _visualWeaponOffset = Vector3.SmoothDamp(
                _visualWeaponOffset, targetOffset, ref _visualWeaponOffsetVelocity, 0.1f,
                Mathf.Infinity, deltaTime);
            _visualWeaponRotation = Vector3.SmoothDamp(
                _visualWeaponRotation, targetRotation, ref _visualWeaponRotationVelocity, 0.1f,
                Mathf.Infinity, deltaTime);
        }
        var rootPositionBeforeRender = root.position;
        var rootRotationBeforeRender = root.rotation;
        _visualWeaponRoot = root;
        _appliedWeaponOffset = _visualWeaponOffset;
        _appliedWeaponRotation = Quaternion.Euler(_visualWeaponRotation);
        root.localPosition += _appliedWeaponOffset;
        root.localRotation *= _appliedWeaponRotation;
        var desiredRootPosition = root.position;
        var desiredRootRotation = root.rotation;
        var weaponMovesWithArm = root.IsChildOf(shoulders[0]) || root.IsChildOf(shoulders[1]);
        if (weaponMovesWithArm)
        {
            root.localPosition -= _appliedWeaponOffset;
            root.localRotation *= Quaternion.Inverse(_appliedWeaponRotation);
            _visualWeaponRoot = null;
            _appliedWeaponOffset = Vector3.zero;
            _appliedWeaponRotation = Quaternion.identity;
        }
        else
        {
            _weaponPositionAfterApply = root.localPosition;
            _weaponRotationAfterApply = root.localRotation;
        }
        var shoulderRotation = desiredRootRotation * Quaternion.Inverse(rootRotationBeforeRender);
        for (var i = 0; i < _visualShoulders.Length; i++)
        {
            _shoulderPositionsBeforeRender[i] = shoulders[i].position;
            _shoulderRotationsBeforeRender[i] = shoulders[i].rotation;
        }
        for (var i = 0; i < _visualShoulders.Length; i++)
        {
            var shoulder = shoulders[i];
            var otherShoulder = shoulders[1 - i];
            if (shoulder.IsChildOf(root) || shoulder.IsChildOf(otherShoulder))
            {
                continue;
            }

            _visualShoulders[i] = shoulder;
            shoulder.SetPositionAndRotation(
                desiredRootPosition + shoulderRotation * (_shoulderPositionsBeforeRender[i] - rootPositionBeforeRender),
                shoulderRotation * _shoulderRotationsBeforeRender[i]);
        }
    }

    private void RestoreWeaponVisual()
    {
        for (var i = 0; i < _visualShoulders.Length; i++)
        {
            if (_visualShoulders[i] != null)
            {
                _visualShoulders[i].SetPositionAndRotation(
                    _shoulderPositionsBeforeRender[i], _shoulderRotationsBeforeRender[i]);
                _visualShoulders[i] = null;
            }
        }

        if (_visualWeaponRoot != null)
        {
            if ((_visualWeaponRoot.localPosition - _weaponPositionAfterApply).sqrMagnitude < 0.000001f)
            {
                _visualWeaponRoot.localPosition -= _appliedWeaponOffset;
            }
            if (Quaternion.Angle(_visualWeaponRoot.localRotation, _weaponRotationAfterApply) < 0.05f)
            {
                _visualWeaponRoot.localRotation *= Quaternion.Inverse(_appliedWeaponRotation);
            }
        }

        _visualWeaponRoot = null;
        _appliedWeaponOffset = Vector3.zero;
        _appliedWeaponRotation = Quaternion.identity;
    }

    internal void RestoreWeaponVisualAfterRender()
    {
        RestoreWeaponVisual();
    }

    internal void AddImpact(Player player, float force)
    {
        if (!IsActiveFor(player) || !_settings.CameraImpactsEnabled.Value)
        {
            return;
        }

        var amount = Mathf.Clamp(force, 0f, 2f) * _settings.ImpactStrength.Value;
        _impactRotation += new Vector3(
            Random.Range(-1.2f, 0.3f) * amount,
            Random.Range(-0.7f, 0.7f) * amount,
            Random.Range(-1.2f, 1.2f) * amount);
        _impactRotation = Vector3.ClampMagnitude(_impactRotation, 5f);
    }

    internal bool TryGetInteractionRay(Player player, out Ray interactionRay)
    {
        interactionRay = default;
        if (!IsActiveFor(player) || _interactionRayFrame < 0)
        {
            return false;
        }

        interactionRay = _interactionRay;
        return true;
    }

    internal bool DeferInteractionCast(Player player)
    {
        if (!IsActiveFor(player)
            || _interactionRayFrame == Time.frameCount
            || Time.deltaTime <= 0f)
        {
            return false;
        }

        _interactionCastPending = true;
        return true;
    }

    internal bool TryAdjustGrenadeDirection(
        Player player,
        Vector3 originalDirection,
        out Vector3 adjustedDirection)
    {
        adjustedDirection = originalDirection;
        if (!IsActiveFor(player) || !_hasViewRotationCorrection)
        {
            return false;
        }

        adjustedDirection = _viewRotationCorrection * originalDirection;
        return true;
    }

    internal void Reset()
    {
        RestoreWeaponVisual();
        if (_weaponRenderHook != null)
        {
            _weaponRenderHook.Controller = null;
            UnityEngine.Object.Destroy(_weaponRenderHook);
            _weaponRenderHook = null;
        }
        RestoreFieldOfView();
        DestroyFlashlight();
        _flashlightEnabled = false;
        RestoreLensDistortion(true);
        RestoreVignette(true);
        RestoreChromaticAberration(true);
        RestoreDepthOfField(true);
        RestoreMotionBlur(true);
        RestoreGrain(true);
        RestoreColorGrading(true);
        _player = null;
        _camera = null;
        _cameraLodBias = null;
        _nativeFieldOfView = 0f;
        _followRotation = Quaternion.identity;
        _followAngularVelocity = Vector3.zero;
        _hasFollowRotation = false;
        _activationBlend = 0f;
        _viewRotationCorrection = Quaternion.identity;
        _hasViewRotationCorrection = false;
        _movementNoiseTime = 0f;
        _gaitPhase = 0f;
        _movementPosition = Vector3.zero;
        _movementRotation = Vector3.zero;
        _detailedMovementRotation = Vector3.zero;
        _stabilizedMountOffset = Vector3.zero;
        _hasStabilizedMountPosition = false;
        _inertiaPosition = Vector3.zero;
        _inertiaPositionVelocity = Vector3.zero;
        _inertiaRotation = Vector3.zero;
        _inertiaRotationVelocity = Vector3.zero;
        _smoothedLocalVelocity = Vector3.zero;
        _previousSmoothedLocalVelocity = Vector3.zero;
        _hasInertiaSample = false;
        _shotRotation = Vector3.zero;
        _shotRotationVelocity = Vector3.zero;
        _impactRotation = Vector3.zero;
        _impactRotationVelocity = Vector3.zero;
        _turnRoll = 0f;
        _previousViewRotation = Quaternion.identity;
        _hasPreviousViewRotation = false;
        _currentWeaponOperation = null;
        _weaponActionOffset = Vector3.zero;
        _actionFocusRotation = Quaternion.identity;
        _visualWeaponOffset = Vector3.zero;
        _visualWeaponRotation = Vector3.zero;
        _visualWeaponOffsetVelocity = Vector3.zero;
        _visualWeaponRotationVelocity = Vector3.zero;
        _visualWeaponPhase = 0f;
        _hipFireLift = 0f;
        _lastWeaponMotionFrame = -1;
        _lastCameraFrame = -100;
        _interactionRay = default;
        _interactionRayFrame = -100;
        _interactionCastPending = false;
    }

    internal void ApplyLensDistortion(PostProcessLayer postProcessLayer, Camera camera)
    {
        if (_player != null && _player.PointOfView != EPointOfView.FirstPerson)
        {
            Reset();
            return;
        }
        if (postProcessLayer == null
            || !ReferenceEquals(camera, _camera)
            || Time.frameCount - _lastCameraFrame > 2)
        {
            return;
        }

        ApplyLensDistortion(postProcessLayer);
        ApplyVignette(postProcessLayer);
        ApplyChromaticAberration(postProcessLayer);
        ApplyDepthOfField(postProcessLayer);
        ApplyMotionBlur(postProcessLayer);
        ApplyGrain(postProcessLayer);
        ApplyColorGrading(postProcessLayer);
    }

    private void ApplyLensDistortion(PostProcessLayer postProcessLayer)
    {
        var lensDistortion = postProcessLayer.GetSettings<LensDistortion>();
        if (lensDistortion == null)
        {
            return;
        }

        TrackLensDistortion(lensDistortion);
        if (!_settings.ModEnabled.Value
            || !_settings.LensEffectsEnabled.Value
            || !_settings.FisheyeEffectEnabled.Value
            || _settings.FisheyeStrength.Value <= 0.001f)
        {
            RestoreLensDistortion(false);
            return;
        }

        lensDistortion.active = true;
        lensDistortion.enabled.value = true;
        lensDistortion.centerX.value = 0f;
        lensDistortion.centerY.value = 0f;
        lensDistortion.intensityX.value = 1f;
        lensDistortion.intensityY.value = 1f;
        lensDistortion.intensity.value = Mathf.Clamp(
            _settings.FisheyeStrength.Value * 2f,
            0f,
            100f);
        lensDistortion.scale.value = _settings.FisheyeEdgeCrop.Value;
    }

    private void ApplyVignette(PostProcessLayer postProcessLayer)
    {
        var vignette = postProcessLayer.GetSettings<Vignette>();
        if (vignette == null)
        {
            return;
        }

        TrackVignette(vignette);
        var nightVision = NightVisionActive;
        var strength = _settings.LensEffectsEnabled.Value
            ? Mathf.Clamp(_settings.EdgeVignetteStrength.Value, 0f, 0.45f) : 0f;
        if (!_settings.ModEnabled.Value || (!nightVision && strength <= 0.001f))
        {
            RestoreVignette(false);
            return;
        }

        vignette.active = true;
        vignette.enabled.value = true;
        vignette.mode.value = VignetteMode.Classic;
        vignette.color.value = Color.black;
        vignette.center.value = new Vector2(0.5f, 0.5f);
        vignette.intensity.value = nightVision ? 0.82f : Mathf.Min(0.6f, strength * 1.2f);
        vignette.smoothness.value = nightVision ? 0.55f : 0.14f;
        vignette.roundness.value = 1f;
        vignette.rounded.value = true;
    }

    private void ApplyChromaticAberration(PostProcessLayer postProcessLayer)
    {
        var chromaticAberration = postProcessLayer.GetSettings<PostProcessChromaticAberration>();
        if (chromaticAberration == null)
        {
            return;
        }

        TrackChromaticAberration(chromaticAberration);
        var strength = _settings.ChromaticAberrationStrength.Value;
        if (!_settings.ModEnabled.Value || !_settings.LensEffectsEnabled.Value || strength <= 0.001f)
        {
            RestoreChromaticAberration(false);
            return;
        }

        chromaticAberration.active = true;
        chromaticAberration.enabled.value = true;
        chromaticAberration.intensity.value = Mathf.Clamp01(strength);
        chromaticAberration.fastMode.value = false;
    }

    private void ApplyDepthOfField(PostProcessLayer postProcessLayer)
    {
        var depthOfField = postProcessLayer.GetSettings<DepthOfField>();
        if (depthOfField == null)
        {
            return;
        }

        TrackDepthOfField(depthOfField);
        var aiming = _player?.ProceduralWeaponAnimation?.IsAiming == true;
        if (!_settings.ModEnabled.Value
            || !_settings.LensEffectsEnabled.Value
            || aiming)
        {
            RestoreDepthOfField(false);
            return;
        }

        depthOfField.active = true;
        depthOfField.enabled.value = true;
        depthOfField.focusDistance.value = 8f;
        depthOfField.aperture.value = 32f;
        depthOfField.focalLength.value = 8f;
        depthOfField.kernelSize.value = KernelSize.Small;
    }

    private void ApplyMotionBlur(PostProcessLayer postProcessLayer)
    {
        var motionBlur = postProcessLayer.GetSettings<MotionBlur>();
        if (motionBlur == null)
        {
            return;
        }

        TrackMotionBlur(motionBlur);
        var strength = Mathf.Clamp01(_settings.MotionBlurStrength.Value);
        if (!_settings.ModEnabled.Value || !_settings.LensEffectsEnabled.Value || strength <= 0.001f)
        {
            RestoreMotionBlur(false);
            return;
        }

        motionBlur.active = true;
        motionBlur.enabled.value = true;
        motionBlur.shutterAngle.value = Mathf.Lerp(0f, 180f, strength);
        motionBlur.sampleCount.value = Mathf.RoundToInt(Mathf.Lerp(6f, 14f, strength));
    }

    private void ApplyGrain(PostProcessLayer postProcessLayer)
    {
        var grain = postProcessLayer.GetSettings<Grain>();
        if (grain == null)
        {
            return;
        }

        TrackGrain(grain);
        var nightVision = NightVisionActive;
        var visionNoise = nightVision ? NightVisionNoise
            : LowLightActive ? LowLightNoise : 0f;
        var sensorNoise = _settings.OverlayEffectsEnabled.Value ? _settings.SensorNoiseStrength.Value * 0.55f : 0f;
        var intensity = Mathf.Clamp01(sensorNoise + visionNoise * 0.7f);
        if (!_settings.ModEnabled.Value || intensity <= 0.001f)
        {
            RestoreGrain(false);
            return;
        }

        grain.active = true;
        grain.enabled.value = true;
        grain.colored.value = false;
        grain.intensity.value = intensity;
        grain.size.value = Mathf.Lerp(1.1f, nightVision ? 1.8f : 1.45f, visionNoise);
        grain.lumContrib.value = Mathf.Lerp(0.65f, 0.3f, visionNoise);
    }

    private void ApplyColorGrading(PostProcessLayer postProcessLayer)
    {
        var colorGrading = postProcessLayer.GetSettings<ColorGrading>();
        if (colorGrading == null)
        {
            return;
        }

        TrackColorGrading(colorGrading);
        var nightVision = NightVisionActive;
        var visionGain = nightVision ? NightVisionGain : GetLowLightGain();
        var lowLightBlend = Mathf.Clamp01(visionGain / 1.5f);
        var gainBlend = Mathf.Clamp01(visionGain / 4f);
        var exposure = visionGain * (nightVision ? 0.18f : 0.1f);
        if (!_settings.ModEnabled.Value
            || (Mathf.Abs(exposure) <= 0.001f && !nightVision))
        {
            RestoreColorGrading(false);
            return;
        }

        colorGrading.active = true;
        colorGrading.enabled.value = true;
        colorGrading.postExposure.value = _colorGradingPostExposure + exposure;
        colorGrading.saturation.value = nightVision ? 0f : _colorGradingSaturation - lowLightBlend * 88f;
        colorGrading.contrast.value = nightVision ? _colorGradingContrast + 5f : _colorGradingContrast - lowLightBlend * 6f;
        colorGrading.colorFilter.value = nightVision ? new Color(0.25f, 1f, 0.2f, 1f) : _colorGradingColorFilter;
        var gamma = _colorGradingGamma;
        gamma.w += gainBlend * (nightVision ? 0.7f : 0.55f);
        colorGrading.gamma.value = gamma;
    }

    private float GetLowLightGain()
    {
        if (!LowLightActive || NightVisionActive)
        {
            return 0f;
        }

        return LowLightGain;
    }

    private void TrackLensDistortion(LensDistortion lensDistortion)
    {
        if (ReferenceEquals(_lensDistortion, lensDistortion))
        {
            return;
        }

        RestoreLensDistortion(true);
        _lensDistortion = lensDistortion;
        _lensDistortionWasActive = lensDistortion.active;
        _lensDistortionWasEnabled = lensDistortion.enabled.value;
        _lensDistortionIntensity = lensDistortion.intensity.value;
        _lensDistortionCenterX = lensDistortion.centerX.value;
        _lensDistortionCenterY = lensDistortion.centerY.value;
        _lensDistortionIntensityX = lensDistortion.intensityX.value;
        _lensDistortionIntensityY = lensDistortion.intensityY.value;
        _lensDistortionScale = lensDistortion.scale.value;
    }

    private void TrackVignette(Vignette vignette)
    {
        if (ReferenceEquals(_vignette, vignette))
        {
            return;
        }

        RestoreVignette(true);
        _vignette = vignette;
        _vignetteWasActive = vignette.active;
        _vignetteWasEnabled = vignette.enabled.value;
        _vignetteMode = vignette.mode.value;
        _vignetteColor = vignette.color.value;
        _vignetteCenter = vignette.center.value;
        _vignetteIntensity = vignette.intensity.value;
        _vignetteSmoothness = vignette.smoothness.value;
        _vignetteRoundness = vignette.roundness.value;
        _vignetteRounded = vignette.rounded.value;
        _vignetteMask = vignette.mask.value;
        _vignetteOpacity = vignette.opacity.value;
    }

    private void RestoreVignette(bool forget)
    {
        if (_vignette != null)
        {
            _vignette.active = _vignetteWasActive;
            _vignette.enabled.value = _vignetteWasEnabled;
            _vignette.mode.value = _vignetteMode;
            _vignette.color.value = _vignetteColor;
            _vignette.center.value = _vignetteCenter;
            _vignette.intensity.value = _vignetteIntensity;
            _vignette.smoothness.value = _vignetteSmoothness;
            _vignette.roundness.value = _vignetteRoundness;
            _vignette.rounded.value = _vignetteRounded;
            _vignette.mask.value = _vignetteMask;
            _vignette.opacity.value = _vignetteOpacity;
        }

        if (forget)
        {
            _vignette = null;
        }
    }

    private void RestoreLensDistortion(bool forget)
    {
        if (_lensDistortion != null)
        {
            _lensDistortion.active = _lensDistortionWasActive;
            _lensDistortion.enabled.value = _lensDistortionWasEnabled;
            _lensDistortion.intensity.value = _lensDistortionIntensity;
            _lensDistortion.centerX.value = _lensDistortionCenterX;
            _lensDistortion.centerY.value = _lensDistortionCenterY;
            _lensDistortion.intensityX.value = _lensDistortionIntensityX;
            _lensDistortion.intensityY.value = _lensDistortionIntensityY;
            _lensDistortion.scale.value = _lensDistortionScale;
        }

        if (forget)
        {
            _lensDistortion = null;
        }
    }

    private void TrackChromaticAberration(PostProcessChromaticAberration chromaticAberration)
    {
        if (ReferenceEquals(_chromaticAberration, chromaticAberration))
        {
            return;
        }

        RestoreChromaticAberration(true);
        _chromaticAberration = chromaticAberration;
        _chromaticAberrationWasActive = chromaticAberration.active;
        _chromaticAberrationWasEnabled = chromaticAberration.enabled.value;
        _chromaticAberrationIntensity = chromaticAberration.intensity.value;
        _chromaticAberrationFastMode = chromaticAberration.fastMode.value;
    }

    private void RestoreChromaticAberration(bool forget)
    {
        if (_chromaticAberration != null)
        {
            _chromaticAberration.active = _chromaticAberrationWasActive;
            _chromaticAberration.enabled.value = _chromaticAberrationWasEnabled;
            _chromaticAberration.intensity.value = _chromaticAberrationIntensity;
            _chromaticAberration.fastMode.value = _chromaticAberrationFastMode;
        }

        if (forget)
        {
            _chromaticAberration = null;
        }
    }

    private void TrackDepthOfField(DepthOfField depthOfField)
    {
        if (ReferenceEquals(_depthOfField, depthOfField))
        {
            return;
        }

        RestoreDepthOfField(true);
        _depthOfField = depthOfField;
        _depthOfFieldWasActive = depthOfField.active;
        _depthOfFieldWasEnabled = depthOfField.enabled.value;
        _depthOfFieldFocusDistance = depthOfField.focusDistance.value;
        _depthOfFieldAperture = depthOfField.aperture.value;
        _depthOfFieldFocalLength = depthOfField.focalLength.value;
        _depthOfFieldKernelSize = depthOfField.kernelSize.value;
    }

    private void RestoreDepthOfField(bool forget)
    {
        if (_depthOfField != null)
        {
            _depthOfField.active = _depthOfFieldWasActive;
            _depthOfField.enabled.value = _depthOfFieldWasEnabled;
            _depthOfField.focusDistance.value = _depthOfFieldFocusDistance;
            _depthOfField.aperture.value = _depthOfFieldAperture;
            _depthOfField.focalLength.value = _depthOfFieldFocalLength;
            _depthOfField.kernelSize.value = _depthOfFieldKernelSize;
        }

        if (forget)
        {
            _depthOfField = null;
        }
    }

    private void TrackMotionBlur(MotionBlur motionBlur)
    {
        if (ReferenceEquals(_motionBlur, motionBlur))
        {
            return;
        }

        RestoreMotionBlur(true);
        _motionBlur = motionBlur;
        _motionBlurWasActive = motionBlur.active;
        _motionBlurWasEnabled = motionBlur.enabled.value;
        _motionBlurShutterAngle = motionBlur.shutterAngle.value;
        _motionBlurSampleCount = motionBlur.sampleCount.value;
    }

    private void RestoreMotionBlur(bool forget)
    {
        if (_motionBlur != null)
        {
            _motionBlur.active = _motionBlurWasActive;
            _motionBlur.enabled.value = _motionBlurWasEnabled;
            _motionBlur.shutterAngle.value = _motionBlurShutterAngle;
            _motionBlur.sampleCount.value = _motionBlurSampleCount;
        }

        if (forget)
        {
            _motionBlur = null;
        }
    }

    private void TrackGrain(Grain grain)
    {
        if (ReferenceEquals(_grain, grain))
        {
            return;
        }

        RestoreGrain(true);
        _grain = grain;
        _grainWasActive = grain.active;
        _grainWasEnabled = grain.enabled.value;
        _grainColored = grain.colored.value;
        _grainIntensity = grain.intensity.value;
        _grainSize = grain.size.value;
        _grainLuminanceContribution = grain.lumContrib.value;
    }

    private void RestoreGrain(bool forget)
    {
        if (_grain != null)
        {
            _grain.active = _grainWasActive;
            _grain.enabled.value = _grainWasEnabled;
            _grain.colored.value = _grainColored;
            _grain.intensity.value = _grainIntensity;
            _grain.size.value = _grainSize;
            _grain.lumContrib.value = _grainLuminanceContribution;
        }

        if (forget)
        {
            _grain = null;
        }
    }

    private void TrackColorGrading(ColorGrading colorGrading)
    {
        if (ReferenceEquals(_colorGrading, colorGrading))
        {
            return;
        }

        RestoreColorGrading(true);
        _colorGrading = colorGrading;
        _colorGradingWasActive = colorGrading.active;
        _colorGradingWasEnabled = colorGrading.enabled.value;
        _colorGradingPostExposure = colorGrading.postExposure.value;
        _colorGradingSaturation = colorGrading.saturation.value;
        _colorGradingContrast = colorGrading.contrast.value;
        _colorGradingGamma = colorGrading.gamma.value;
        _colorGradingColorFilter = colorGrading.colorFilter.value;
    }

    private void RestoreColorGrading(bool forget)
    {
        if (_colorGrading != null)
        {
            _colorGrading.active = _colorGradingWasActive;
            _colorGrading.enabled.value = _colorGradingWasEnabled;
            _colorGrading.postExposure.value = _colorGradingPostExposure;
            _colorGrading.saturation.value = _colorGradingSaturation;
            _colorGrading.contrast.value = _colorGradingContrast;
            _colorGrading.gamma.value = _colorGradingGamma;
            _colorGrading.colorFilter.value = _colorGradingColorFilter;
        }

        if (forget)
        {
            _colorGrading = null;
        }
    }

    private void UpdateFlashlight()
    {
        if (!_settings.SupportToolsEnabled.Value || !_flashlightEnabled || _camera == null)
        {
            DisableFlashlight();
            return;
        }

        if (_flashlight == null)
        {
            var flashlightObject = new GameObject("Senze Bodycam Flashlight");
            flashlightObject.transform.SetParent(_camera.transform, false);
            flashlightObject.transform.localPosition = new Vector3(0f, -0.04f, 0.1f);
            _flashlight = flashlightObject.AddComponent<Light>();
            _flashlight.type = LightType.Spot;
            _flashlight.color = new Color(1f, 0.96f, 0.86f);
            _flashlight.shadows = LightShadows.Soft;
            _flashlight.intensity = FlashlightIntensity;
            _flashlight.range = FlashlightRange;
            _flashlight.spotAngle = FlashlightBeamAngle;
        }

        _flashlight.enabled = true;
    }

    private void DisableFlashlight()
    {
        if (_flashlight != null)
        {
            _flashlight.enabled = false;
        }
    }

    private void DestroyFlashlight()
    {
        if (_flashlight != null)
        {
            _flashlight.enabled = false;
            UnityEngine.Object.Destroy(_flashlight.gameObject);
            _flashlight = null;
        }
    }

    private void ApplyFieldOfView()
    {
        if (!_settings.WideFieldOfViewEnabled.Value || _camera == null || _camera.aspect <= 0.01f)
        {
            return;
        }

        var horizontalFov = Mathf.Clamp(_settings.HorizontalFieldOfView.Value, 120f, 145f);
        var horizontalRadians = horizontalFov * Mathf.Deg2Rad;
        var verticalRadians = 2f * Mathf.Atan(Mathf.Tan(horizontalRadians * 0.5f) / _camera.aspect);
        var verticalFov = verticalRadians * Mathf.Rad2Deg;
        _camera.fieldOfView = verticalFov;
        _cameraLodBias?.SetBiasByFov(verticalFov);
        _fieldOfViewOverridden = true;
    }

    private void RestoreFieldOfView()
    {
        if (_fieldOfViewOverridden && _camera != null && _nativeFieldOfView > 1f)
        {
            _camera.fieldOfView = _nativeFieldOfView;
            _cameraLodBias?.SetBiasByFov(_nativeFieldOfView);
        }

        _fieldOfViewOverridden = false;
    }

    private void BeginTracking(Player player, Camera camera, CameraManager cameraManager)
    {
        Reset();
        _player = player;
        _camera = camera;
        _weaponRenderHook = camera.gameObject.AddComponent<BodycamWeaponRenderHook>();
        _weaponRenderHook.Controller = this;
        _cameraLodBias = camera.GetComponent<CameraLodBiasController>();
        var nativeFov = cameraManager?.Fov ?? 0f;
        _nativeFieldOfView = nativeFov > 1f && nativeFov < 179f ? nativeFov : camera.fieldOfView;
        PrepareForActivation(camera.transform.rotation);
    }

    private void PrepareForActivation(Quaternion baseRotation)
    {
        _followRotation = baseRotation;
        _followAngularVelocity = Vector3.zero;
        _hasFollowRotation = true;
        _activationBlend = 0f;
        _viewRotationCorrection = Quaternion.identity;
        _hasViewRotationCorrection = false;
        _movementNoiseTime = 0f;
        _gaitPhase = 0f;
        _movementPosition = Vector3.zero;
        _movementRotation = Vector3.zero;
        _detailedMovementRotation = Vector3.zero;
        _stabilizedMountOffset = Vector3.zero;
        _hasStabilizedMountPosition = false;
        _inertiaPosition = Vector3.zero;
        _inertiaPositionVelocity = Vector3.zero;
        _inertiaRotation = Vector3.zero;
        _inertiaRotationVelocity = Vector3.zero;
        _smoothedLocalVelocity = Vector3.zero;
        _previousSmoothedLocalVelocity = Vector3.zero;
        _hasInertiaSample = false;
        _shotRotation = Vector3.zero;
        _shotRotationVelocity = Vector3.zero;
        _impactRotation = Vector3.zero;
        _impactRotationVelocity = Vector3.zero;
        _turnRoll = 0f;
        _previousViewRotation = baseRotation;
        _hasPreviousViewRotation = false;
        _currentWeaponOperation = null;
        _weaponActionOffset = Vector3.zero;
        _actionFocusRotation = Quaternion.identity;
    }

    private void UpdateRotationSpring(Quaternion targetRotation, float deltaTime)
    {
        if (!_hasFollowRotation)
        {
            _followRotation = targetRotation;
            _followAngularVelocity = Vector3.zero;
            _hasFollowRotation = true;
            return;
        }

        var cameraWeight = _settings.CameraMotionEnabled.Value ? _settings.CameraWeight.Value : 0f;
        if (cameraWeight <= 0.001f)
        {
            _followRotation = targetRotation;
            _followAngularVelocity = Vector3.zero;
            return;
        }

        var angularFrequency = Mathf.Lerp(28f, 6.4f, cameraWeight);
        var damping = Mathf.Lerp(1.05f, 0.82f, cameraWeight);
        var softenSmallTurns = GetNativeAdsBlend(_player?.ProceduralWeaponAnimation) < 0.01f;
        var maximumLag = 22f * cameraWeight;
        var remainingTime = deltaTime;
        while (remainingTime > 0f)
        {
            var step = Mathf.Min(remainingTime, 1f / 120f);
            remainingTime -= step;

            var errorRotation = targetRotation * Quaternion.Inverse(_followRotation);
            errorRotation.ToAngleAxis(out var errorAngle, out var errorAxis);
            if (errorAngle > 180f)
            {
                errorAngle -= 360f;
            }

            var error = Vector3.zero;
            if (Mathf.Abs(errorAngle) > 0.0001f && errorAxis.sqrMagnitude > 0.0001f)
            {
                error = errorAxis.normalized * (errorAngle * Mathf.Deg2Rad);
            }

            var currentDamping = damping;
            if (softenSmallTurns)
            {
                var turnAmount = Mathf.Clamp01(Mathf.Abs(errorAngle) / SmallTurnDampingRange);
                var dampingBlend = Mathf.SmoothStep(0f, 1f, turnAmount);
                currentDamping = Mathf.Lerp(1.35f, damping, dampingBlend);
            }

            var angularAcceleration = error * (angularFrequency * angularFrequency)
                - _followAngularVelocity * (2f * currentDamping * angularFrequency);
            _followAngularVelocity += angularAcceleration * step;
            _followAngularVelocity = Vector3.ClampMagnitude(_followAngularVelocity, 12f);

            var rotationStep = _followAngularVelocity * step;
            var rotationStepAngle = rotationStep.magnitude;
            if (rotationStepAngle > 0.000001f)
            {
                _followRotation = Quaternion.AngleAxis(
                    rotationStepAngle * Mathf.Rad2Deg,
                    rotationStep / rotationStepAngle) * _followRotation;
            }
        }

        if (Quaternion.Angle(_followRotation, targetRotation) > maximumLag)
        {
            _followRotation = Quaternion.RotateTowards(targetRotation, _followRotation, maximumLag);
        }
    }

    private Vector3 GetStabilizedMountPosition(
        Player player,
        Vector3 vanillaCameraPosition,
        Vector3 animatedBodyPosition,
        Vector3 velocity,
        float deltaTime)
    {
        var playerTransform = player.Transform;
        var mountOffset = playerTransform.InverseTransformVector(
            animatedBodyPosition - vanillaCameraPosition);
        if (!_hasStabilizedMountPosition || mountOffset.sqrMagnitude > 2.25f)
        {
            _stabilizedMountOffset = mountOffset;
            _hasStabilizedMountPosition = true;
            return vanillaCameraPosition
                + playerTransform.TransformVector(_stabilizedMountOffset);
        }

        var horizontalSmoothing = 1f - Mathf.Exp(-10f * deltaTime);
        _stabilizedMountOffset.x = Mathf.Lerp(
            _stabilizedMountOffset.x,
            mountOffset.x,
            horizontalSmoothing);
        _stabilizedMountOffset.z = Mathf.Lerp(
            _stabilizedMountOffset.z,
            mountOffset.z,
            horizontalSmoothing);

        var horizontalVelocity = velocity;
        horizontalVelocity.y = 0f;
        var verticalDifference = mountOffset.y - _stabilizedMountOffset.y;
        var isMoving = horizontalVelocity.sqrMagnitude > 0.0225f;
        if (!isMoving || Mathf.Abs(verticalDifference) > 0.06f)
        {
            var verticalFollowSpeed = isMoving ? 3f : 10f;
            var verticalSmoothing = 1f - Mathf.Exp(-verticalFollowSpeed * deltaTime);
            _stabilizedMountOffset.y = Mathf.Lerp(
                _stabilizedMountOffset.y,
                mountOffset.y,
                verticalSmoothing);
        }

        return vanillaCameraPosition
            + playerTransform.TransformVector(_stabilizedMountOffset);
    }

    private void UpdateMovement(Quaternion baseRotation, Vector3 velocity, float deltaTime)
    {
        var horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        var speed = horizontalVelocity.magnitude;
        var speedFactor = Mathf.Clamp01(speed / 4.5f);

        var targetPosition = Vector3.zero;
        var targetRotation = Vector3.zero;
        var detailedRotation = Vector3.zero;
        if (speed > 0.15f)
        {
            _movementNoiseTime += deltaTime * (0.85f + speed * 0.42f);
            var localVelocity = Quaternion.Inverse(baseRotation) * horizontalVelocity;
            var strafe = Mathf.Clamp(localVelocity.x / 5f, -1f, 1f);
            var strength = _settings.MovementIntensity.Value * 1.8f * speedFactor;

            var lateralNoise = SignedPerlin(13.7f, _movementNoiseTime * 0.93f);
            var verticalNoise = SignedPerlin(29.1f, _movementNoiseTime * 1.27f);
            var forwardNoise = SignedPerlin(47.3f, _movementNoiseTime * 0.71f);
            var pitchNoise = SignedPerlin(61.9f, _movementNoiseTime * 1.11f);
            var yawNoise = SignedPerlin(79.4f, _movementNoiseTime * 0.83f);
            var rollNoise = SignedPerlin(97.8f, _movementNoiseTime * 0.67f);

            targetPosition.x = lateralNoise * 0.0022f * strength;
            targetPosition.y = verticalNoise * 0.00035f * strength;
            targetPosition.z = forwardNoise * 0.0011f * strength;
            targetRotation.x = pitchNoise * 0.22f * strength;
            targetRotation.y = yawNoise * 0.15f * strength;
            targetRotation.z = (rollNoise * 0.58f - strafe * 0.22f) * strength;

            var movementAmount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 2.4f, speed));
            var runAmount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.3f, 6f, speed));
            var verticalMovement = 1f - Mathf.SmoothStep(
                0f,
                1f,
                Mathf.InverseLerp(0.5f, 2f, Mathf.Abs(velocity.y)));
            var strideFrequency = Mathf.Lerp(1.55f, 2.55f, runAmount);
            _gaitPhase += deltaTime * strideFrequency * Mathf.PI * 2f;
            if (_gaitPhase > Mathf.PI * 2000f)
            {
                _gaitPhase -= Mathf.PI * 2000f;
            }

            var gaitVariation = 1f + SignedPerlin(113.2f, _movementNoiseTime * 0.24f) * 0.08f;
            var gaitStrength = _settings.MovementIntensity.Value
                * movementAmount
                * verticalMovement
                * gaitVariation;
            var verticalStep = Mathf.Sin(_gaitPhase);
            var alternatingStep = Mathf.Sin(_gaitPhase * 0.5f);

            targetPosition.x += alternatingStep * Mathf.Lerp(0.00045f, 0.0009f, runAmount) * gaitStrength;
            targetPosition.y += verticalStep * Mathf.Lerp(0.0018f, 0.0034f, runAmount) * gaitStrength;
            targetRotation.x += -verticalStep * Mathf.Lerp(0.12f, 0.24f, runAmount) * gaitStrength;
            targetRotation.z += alternatingStep * Mathf.Lerp(0.16f, 0.34f, runAmount) * gaitStrength;
            if (_settings.DetailedCameraMotionEnabled.Value)
            {
                detailedRotation.x = -verticalStep * 0.22f * (_settings.StepNod.Value * 2f) * movementAmount;
                detailedRotation.z = alternatingStep * 0.35f * (_settings.StepRoll.Value * 2f) * movementAmount;
            }
        }
        else if (_settings.DetailedCameraMotionEnabled.Value)
        {
            _movementNoiseTime += deltaTime * 0.45f;
            var idle = _settings.IdleShake.Value * 2f;
            detailedRotation.x = SignedPerlin(141.1f, _movementNoiseTime) * 0.08f * idle;
            detailedRotation.z = SignedPerlin(157.3f, _movementNoiseTime * 0.8f) * 0.09f * idle;
        }

        var smoothing = 1f - Mathf.Exp(-8.5f * deltaTime);
        _movementPosition = Vector3.Lerp(_movementPosition, targetPosition, smoothing);
        _movementRotation = Vector3.Lerp(_movementRotation, targetRotation, smoothing);
        _detailedMovementRotation = Vector3.Lerp(_detailedMovementRotation, detailedRotation, smoothing);
    }

    private static float SignedPerlin(float seed, float time)
    {
        return Mathf.PerlinNoise(seed, time) * 2f - 1f;
    }

    private void UpdateShotKick(float deltaTime)
    {
        _shotRotation = Vector3.SmoothDamp(
            _shotRotation,
            Vector3.zero,
            ref _shotRotationVelocity,
            0.11f,
            Mathf.Infinity,
            deltaTime);
        _impactRotation = Vector3.SmoothDamp(
            _impactRotation,
            Vector3.zero,
            ref _impactRotationVelocity,
            0.18f,
            Mathf.Infinity,
            deltaTime);

        if (!_settings.CameraMotionEnabled.Value)
        {
            _shotRotation.x = 0f;
            _shotRotation.y = 0f;
            _shotRotationVelocity.x = 0f;
            _shotRotationVelocity.y = 0f;
        }
        if (!_settings.SecondaryShotReactionEnabled.Value)
        {
            _shotRotation.z = 0f;
            _shotRotationVelocity.z = 0f;
        }
        if (!_settings.CameraImpactsEnabled.Value)
        {
            _impactRotation = Vector3.zero;
            _impactRotationVelocity = Vector3.zero;
        }
    }

    private void UpdateTurnRoll(Quaternion viewRotation, float deltaTime)
    {
        if (!_hasPreviousViewRotation)
        {
            _previousViewRotation = viewRotation;
            _hasPreviousViewRotation = true;
            return;
        }

        var previousForward = Vector3.ProjectOnPlane(_previousViewRotation * Vector3.forward, Vector3.up);
        var currentForward = Vector3.ProjectOnPlane(viewRotation * Vector3.forward, Vector3.up);
        var yawChange = Vector3.SignedAngle(previousForward, currentForward, Vector3.up);
        _previousViewRotation = viewRotation;
        var strength = _settings.DetailedCameraMotionEnabled.Value ? _settings.TurnRoll.Value * 2f : 0f;
        var maximumTilt = 3f * Mathf.Max(1f, _settings.TurnRoll.Value);
        var target = Mathf.Clamp(
            -yawChange / Mathf.Max(deltaTime, 0.001f) * 0.012f * strength,
            -maximumTilt,
            maximumTilt);
        _turnRoll = ExpLerp(_turnRoll, target, 8f, deltaTime);
    }

    private void UpdateWeaponAction(Player player, Vector3 cameraPosition, Quaternion viewRotation, float deltaTime)
    {
        var firearm = player.HandsController as Player.FirearmController;
        var operation = firearm?.CurrentOperation;
        var weaponRoot = player.ProceduralWeaponAnimation?.HandsContainer?.WeaponRootAnim;
        var isAction = operation is Player.FirearmController.BaseReloadOperation
            || operation is Player.FirearmController.RechamberOperation
            || operation is Player.FirearmController.UtilityOperation;

        if (!_settings.WeaponActionCameraEnabled.Value || !isAction || weaponRoot == null)
        {
            _currentWeaponOperation = null;
            _weaponActionOffset = Vector3.Lerp(_weaponActionOffset, Vector3.zero,
                1f - Mathf.Exp(-8f * deltaTime));
            _actionFocusRotation = Quaternion.Slerp(_actionFocusRotation, Quaternion.identity,
                1f - Mathf.Exp(-8f * deltaTime));
            return;
        }

        var animationPosition = weaponRoot.localPosition;
        if (ReferenceEquals(weaponRoot, _visualWeaponRoot))
        {
            animationPosition -= _appliedWeaponOffset;
        }

        var leftPalm = player.PlayerBones?.LeftPalm;
        var handPosition = leftPalm != null
            ? player.Transform.Original.InverseTransformPoint(leftPalm.position)
            : Vector3.zero;
        if (!ReferenceEquals(_currentWeaponOperation, operation))
        {
            _currentWeaponOperation = operation;
            _weaponActionStartPosition = animationPosition;
            _weaponActionStartHandPosition = handPosition;
        }

        var weaponMovement = player.Transform.TransformVector(
            animationPosition - _weaponActionStartPosition);
        var handMovement = leftPalm != null
            ? player.Transform.TransformVector(handPosition - _weaponActionStartHandPosition)
            : Vector3.zero;
        var target = (weaponMovement * 1.1f + handMovement * 0.65f)
            * _settings.WeaponActionFollow.Value;
        target = Vector3.ClampMagnitude(target, 0.2f);
        _weaponActionOffset = Vector3.Lerp(_weaponActionOffset, target,
            1f - Mathf.Exp(-7f * deltaTime));

        var targetLook = Quaternion.identity;
        var utility = operation as Player.FirearmController.UtilityOperation;
        var isMagazineCheck = utility != null
            && utility._utilityOperationType == Player.FirearmController.UtilityOperation.EUtilityType.CheckMagazine;
        var isReload = operation is Player.FirearmController.BaseReloadOperation;
        var focusAngle = 0f;
        if (isMagazineCheck)
        {
            focusAngle = 35f * _settings.MagazineLook.Value;
        }
        else if (isReload)
        {
            focusAngle = 25f * _settings.WeaponActionFollow.Value;
        }
        if (leftPalm != null && focusAngle > 0f)
        {
            var lookDirection = leftPalm.position - cameraPosition;
            if (lookDirection.sqrMagnitude > 0.01f)
            {
                var handRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                targetLook = Quaternion.RotateTowards(
                    Quaternion.identity,
                    Quaternion.Inverse(viewRotation) * handRotation,
                    focusAngle);
            }
        }

        _actionFocusRotation = Quaternion.Slerp(_actionFocusRotation, targetLook,
            1f - Mathf.Exp(-9f * deltaTime));
    }

    private void UpdateMotionInertia(Quaternion baseRotation, Vector3 velocity, float deltaTime)
    {
        var forward = Vector3.ProjectOnPlane(baseRotation * Vector3.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }
        forward.Normalize();
        var right = Vector3.Cross(Vector3.up, forward).normalized;

        var horizontalVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        var localVelocity = new Vector3(
            Vector3.Dot(horizontalVelocity, right),
            0f,
            Vector3.Dot(horizontalVelocity, forward));

        if (!_hasInertiaSample)
        {
            _smoothedLocalVelocity = localVelocity;
            _previousSmoothedLocalVelocity = localVelocity;
            _hasInertiaSample = true;
        }

        var velocitySmoothing = 1f - Mathf.Exp(-10f * deltaTime);
        _smoothedLocalVelocity = Vector3.Lerp(_smoothedLocalVelocity, localVelocity, velocitySmoothing);
        var localAcceleration = (_smoothedLocalVelocity - _previousSmoothedLocalVelocity)
            / Mathf.Max(deltaTime, 0.001f);
        _previousSmoothedLocalVelocity = _smoothedLocalVelocity;
        localAcceleration.x = Mathf.Clamp(localAcceleration.x, -18f, 18f);
        localAcceleration.z = Mathf.Clamp(localAcceleration.z, -18f, 18f);

        var strength = _settings.MovementIntensity.Value;
        var targetPosition = new Vector3(
            Mathf.Clamp(-localAcceleration.x * 0.00055f, -0.018f, 0.018f),
            0f,
            Mathf.Clamp(-localAcceleration.z * 0.00075f, -0.020f, 0.020f)) * strength;
        var targetRotation = new Vector3(
            Mathf.Clamp(localAcceleration.z * 0.055f, -2.5f, 2.5f),
            Mathf.Clamp(-localAcceleration.x * 0.022f, -3.0f, 3.0f),
            Mathf.Clamp(localAcceleration.x * 0.070f, -1.8f, 1.8f)) * strength;

        const float response = 0.12f;
        _inertiaPosition = Vector3.SmoothDamp(
            _inertiaPosition,
            targetPosition,
            ref _inertiaPositionVelocity,
            response,
            Mathf.Infinity,
            deltaTime);
        _inertiaRotation = Vector3.SmoothDamp(
            _inertiaRotation,
            targetRotation,
            ref _inertiaRotationVelocity,
            response,
            Mathf.Infinity,
            deltaTime);
    }

    private static float GetNativeAdsBlend(ProceduralWeaponAnimation weaponAnimation)
    {
        if (weaponAnimation == null)
        {
            return 0f;
        }

        return Mathf.Clamp01(AimingWeightRef(weaponAnimation));
    }

    private static float ExpLerp(float current, float target, float speed, float deltaTime)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * deltaTime));
    }
}
