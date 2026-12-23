using BepInEx.Logging;
using EFT;
using EFT.Animations;
using EFT.CameraControl;
using HarmonyLib;
using UnityEngine;



namespace SenzeBodycam;

internal sealed class BodyCameraController
{
    private const float CenteredBodyMountOffsetX = 0.1291221f;
    private const float SmallTurnDampingRange = 2f;
    private const float FlashlightIntensity = 0.3f;
    private const float FlashlightRange = 25f;
    private const float FlashlightBeamAngle = 75f;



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
    private bool _reportedDetailedMovement;
    private bool _reportedShotRoll;
    private bool _reportedImpact;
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
    internal Player OverlayPlayer => _player;

    internal Camera OverlayCamera => _camera;

    internal bool IsActiveFor(Player player)
    {
        return player != null
            && GameObjectIdentity.Same(player, _player)
            && _settings.ModEnabled.Value
            && Time.frameCount - _lastCameraFrame <= 2
            && HasFirstPersonView(player);
    }

    internal bool ShouldDrawOverlay =>
        _settings.ModEnabled.Value
        && _player != null
        && Time.frameCount - _lastCameraFrame <= 2
        && HasFirstPersonView(_player);

    internal static bool HasFirstPersonView(Player player)
    {
        return player != null && player.PlayerBody?.PointOfView?.Value == EPointOfView.FirstPerson;
    }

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

        if (_settings.SupportToolsEnabled.Value && ShortcutInput.IsDown(_settings.ToggleNightVisionKey.Value))
        {
            _settings.NightVisionEnabled.Value = !_settings.NightVisionEnabled.Value;
            _logger.LogInfo($"Bodycam Night Vision {(_settings.NightVisionEnabled.Value ? "enabled" : "disabled")}.");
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
                || Time.frameCount - _lastCameraFrame > 2
                || !HasFirstPersonView(_player)))
        {
            Reset();
        }
    }

    internal void Apply(PlayerCameraController cameraController)
    {
        var player = cameraController?.Player;
        var camera = cameraController?.Camera;
        var active = _settings.ModEnabled.Value;
        if (player == null || !player.IsYourPlayer)
        {
            return;
        }

        if (camera == null || !HasFirstPersonView(player) || !active)
        {
            if (_player != null)
            {
                Reset();
            }
            return;
        }

        if (!GameObjectIdentity.Same(_player, player) || !GameObjectIdentity.Same(_camera, camera))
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
            || !GameObjectIdentity.Same(player, _player)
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
            if (!_reportedShotRoll)
            {
                _reportedShotRoll = true;
                _logger.LogInfo($"Bodycam shot roll sample: {_shotRotation.z:F3} degrees.");
            }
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
        if (!_reportedImpact)
        {
            _reportedImpact = true;
            _logger.LogInfo($"Bodycam impact sample: {_impactRotation.magnitude:F3} degrees.");
        }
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
            UnityEngine.Object.Destroy(_weaponRenderHook);
            _weaponRenderHook = null;
        }
        RestoreFieldOfView();
        DestroyFlashlight();
        _flashlightEnabled = false;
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
        _reportedDetailedMovement = false;
        _reportedShotRoll = false;
        _reportedImpact = false;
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

    private void BeginTracking(Player player, Camera camera, ICameraManager cameraManager)
    {
        Reset();
        _player = player;
        _camera = camera;
        _weaponRenderHook = camera.gameObject.AddComponent<BodycamWeaponRenderHook>();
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
        if (!_reportedDetailedMovement && speed > 1f && _detailedMovementRotation.sqrMagnitude > 0.0001f)
        {
            _reportedDetailedMovement = true;
            _logger.LogInfo($"Bodycam detailed movement sample: pitch={_detailedMovementRotation.x:F3}, roll={_detailedMovementRotation.z:F3} degrees.");
        }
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
        if (GameObjectIdentity.Same(weaponRoot, _visualWeaponRoot))
        {
            animationPosition -= _appliedWeaponOffset;
        }

        var leftPalm = player.PlayerBones?.LeftPalm;
        var handPosition = leftPalm != null
            ? player.Transform.Original.InverseTransformPoint(leftPalm.position)
            : Vector3.zero;
        if (!GameObjectIdentity.Same(_currentWeaponOperation, operation))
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

        return Mathf.Clamp01(weaponAnimation._aimingWeight);
    }

    private static float ExpLerp(float current, float target, float speed, float deltaTime)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * deltaTime));
    }
}
