using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Third-person orbit camera, tunable from "cinematic and floaty" to "Minecraft-locked".
///
/// CONTROLS
///   · Mouse X orbits, Mouse Y looks up/down
///   · Right stick on a gamepad looks (after the deadzone)
///   · Wheel zooms
///   · Right mouse swaps which shoulder it looks over
///   · Click grabs the cursor, Escape releases it
///
/// WORKS WITH EITHER HIERARCHY
///   Player > Body + Main Camera   (camera is a child — orbits around the player)
///   Player, Main Camera           (camera is a sibling — drag Player into Target)
///
/// START HERE — three knobs decide how it feels:
///   Stiffness    0 = Minecraft (camera is welded to you). Higher = floatier.
///   Sensitivity  ~2 is normal, 4 is fast, 6+ is twitchy.
///   Auto Align   off for total mouse control, on for console-style drift-behind.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The player capsule. If empty, walks up parents looking for PlayerFacing, " +
             "then falls back to any PlayerFacing in the scene.")]
    public Transform target;

    [Tooltip("The camera to move. If empty, uses a Camera on this object, then any child.")]
    public Camera cam;

    // ------------------------------------------------------------------
    //  FEEL — the three dials that actually matter
    // ------------------------------------------------------------------

    [Header("Lock-on (read by PlayerCombat)")]
    [Tooltip("What the camera should frame. Usually the player's locked enemy. " +
             "Leave empty — PlayerCombat fills it in.")]
    public Transform lockTarget;

    [Tooltip("Aim slightly above the target's centre of mass, as a fraction of its height.")]
    [Range(0f, 0.5f)] public float lockAimBias = 0.15f;

    [Header("Giant boss framing")]
    [Tooltip("Distance grows with the target's height so a colossus fits in frame.")]
    public bool scaleDistanceToTargetHeight = true;

    [Tooltip("distance = clamp(height * this + base, min, max).")]
    public float heightDistanceFactor = 0.9f;
    public float heightDistanceBase = 2f;

    [Tooltip("Hard ceiling. Past this the player is a dot and you are watching a cutscene.")]
    public float maxLockDistance = 14f;

    [Tooltip("Above this height ratio, tilt down and look up — the low hero angle.")]
    public float heroAngleHeightRatio = 3f;

    [Tooltip("How far the camera tilts for the hero angle, in degrees.")]
    [Range(0f, 25f)] public float heroAnglePitch = 10f;

    [Tooltip("Seconds to blend in and out of lock framing. 0 = instant.")]
    public float lockBlendTime = 0.25f;

    [Header("Feel")]
    [Tooltip("0 = welded to the mouse, Minecraft-style, zero lag. 0.05 = subtle weight. " +
             "0.15 = cinematic. Above 0.3 it starts to feel disconnected.")]
    [Range(0f, 0.4f)] public float stiffness = 0f;

    [Tooltip("Degrees of turn per unit of mouse movement. 1.5-2.5 normal, 3-5 fast, 6+ twitchy.")]
    [Range(0.2f, 12f)] public float sensitivity = 2.2f;

    [Tooltip("Degrees per second for the right stick on a gamepad.")]
    [Range(30f, 600f)] public float stickSensitivity = 220f;

    [Tooltip("Metres above the player's feet that the camera aims at.")]
    public float lookHeight = 1.4f;

    [Tooltip("How far you can look UP. -70 is a lot of sky, -35 is a little.")]
    public float minPitch = -70f;

    [Tooltip("How far you can look DOWN. 89 is straight down. Never use 90 — it flips.")]
    public float maxPitch = 89f;

    // ------------------------------------------------------------------
    //  DISTANCE
    // ------------------------------------------------------------------

    [Header("Distance")]
    public float distance = 5f;
    public float minDistance = 1.5f;
    public float maxDistance = 12f;
    [Tooltip("How fast the zoom settles after a wheel notch. Higher = snappier.")]
    public float zoomSharpness = 10f;

    // ------------------------------------------------------------------
    //  POSITION FOLLOW
    // ------------------------------------------------------------------

    [Header("Position follow")]
    [Tooltip("How firmly the camera's pivot tracks the player. 0 = perfectly rigid. " +
             "Lower values make fast strafes swing wide.")]
    [Range(0f, 40f)] public float followSharpness = 14f;

    [Tooltip("Let the pivot trail behind fast movement. 0 = locked on. " +
             "Rise with stiffness, not against it.")]
    [Range(0f, 1f)] public float positionalLag = 0.25f;

    [Tooltip("Vertical lag only. Smooths out stair-steps and jump landings without " +
             "delaying horizontal tracking.")]
    [Range(0f, 40f)] public float verticalFollowSharpness = 8f;

    // ------------------------------------------------------------------
    //  SHOULDER
    // ------------------------------------------------------------------

    [Header("Shoulder offset")]
    [Tooltip("Shifts the camera sideways for an over-the-shoulder view. 0 = centred.")]
    public float shoulderOffset = 0.5f;
    public float shoulderSharpness = 8f;
    [Tooltip("Held right mouse swaps to the opposite shoulder.")]
    public bool rightMouseSwapsShoulder = true;

    // ------------------------------------------------------------------
    //  AUTO ALIGN
    // ------------------------------------------------------------------

    [Header("Auto align")]
    [Tooltip("Console-style: after a pause, drift back behind the player while moving. " +
             "OFF gives you total mouse authority, like Minecraft.")]
    public bool autoAlign = false;
    public float alignSharpness = 2.5f;
    [Tooltip("Seconds after the last mouse movement before auto-align resumes.")]
    public float alignDelay = 1.2f;
    [Tooltip("Only auto-align when the player is moving at least this fast (0-1).")]
    [Range(0f, 1f)] public float alignMinSpeed = 0.2f;

    // ------------------------------------------------------------------
    //  COLLISION
    // ------------------------------------------------------------------

    [Header("Collision")]
    [Tooltip("Radius of the sphere swept from the player to the camera. Raise it if the " +
             "camera still pokes through thin walls.")]
    public float collisionRadius = 0.3f;

    [Tooltip("Layers the camera must not clip through. Set this to Everything except the " +
             "Player's layer, or leave it on Everything and keep Ignore Self on.")]
    public LayerMask collisionMask = ~0;

    [Tooltip("Never let the camera collide with the player's own body. This matters when " +
             "Look Height puts the aim point outside the capsule — without it the camera " +
             "slams into the player and jitters.")]
    public bool ignoreSelf = true;

    [Tooltip("How quickly the camera recovers when you walk away from a wall. " +
             "Snapping in is instant, easing out is this.")]
    [Range(0f, 20f)] public float collisionRecoverSharpness = 6f;

    // ------------------------------------------------------------------
    //  EXTRAS
    // ------------------------------------------------------------------

    [Header("Sprint FOV")]
    [Tooltip("Field of view at rest.")]
    public float baseFov = 65f;
    [Tooltip("Extra degrees of FOV at full sprint. 0 disables the effect.")]
    public float sprintFovKick = 6f;
    public float fovSharpness = 6f;

    [Header("Cursor")]
    public bool lockCursorOnPlay = true;
    [Tooltip("Automatically re-capture the cursor when you click in the Game view.")]
    public bool clickToRecapture = true;

    [Header("Diagnostics")]
    [Tooltip("Log setup problems to the Console on Play — empty Target, camera parented " +
             "under a scaled object, and so on.")]
    public bool logSetupProblems = true;

    // ------------------------------------------------------------------
    //  runtime
    // ------------------------------------------------------------------

    private float _yaw;
    private float _pitch = 20f;
    private float _yawSmooth;
    private float _pitchSmooth;
    private float _currentDistance;
    private float _desiredDistance;
    private float _blockedDistance = -1f;
    private float _currentShoulder;
    private float _shoulderTarget;
    private Vector3 _pivotSmooth;
    private float _pivotYSmooth;
    private Vector3 _previousTargetPosition;
    private bool _crouching;
    private float _timeSinceLook = 10f;
    private float _shakeAmount;
    private float _shakeDecay = 1f;
    private PlayerFacing _facing;
    private bool _cursorWanted;
    private Collider[] _selfColliders;
    private float _lockBlend;             // 0 = explore framing, 1 = full lock framing
    private Collider _lockCollider;
    private float _lockTargetHeight = 2f;
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[8];

    public static ThirdPersonCamera Instance { get; private set; }

    /// <summary>Camera yaw in degrees. Player movement uses this to orient itself.</summary>
    public float Yaw => _yawSmooth;

    /// <summary>Camera pitch in degrees, positive looking down.</summary>
    public float Pitch => _pitchSmooth;

    /// <summary>True when the cursor is captured, so mouse look should be active.</summary>
    private bool LookActive => Cursor.lockState == CursorLockMode.Locked;

    private void Awake()
    {
        if (Instance == null) Instance = this;

        ResolveTarget();
        ResolveCamera();

        _facing = target != null ? target.GetComponentInParent<PlayerFacing>() : null;
        if (ignoreSelf && target != null) _selfColliders = target.GetComponentsInChildren<Collider>(true);

        _desiredDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        _currentDistance = _desiredDistance;
        _currentShoulder = shoulderOffset;
        _shoulderTarget = shoulderOffset;

        _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
        _pitchSmooth = _pitch;

        if (target != null)
        {
            _pivotSmooth = Pivot();
            _pivotYSmooth = _pivotSmooth.y;
            _previousTargetPosition = target.position;
        }

        if (cam != null) cam.fieldOfView = baseFov;
    }

    private void Start()
    {
        if (lockCursorOnPlay) GrabCursor();
        SnapToTarget();          // frame 1 should be framed correctly, not swooping in
        if (logSetupProblems) ValidateSetup();
    }

    private void OnDisable()
    {
        // Leaving Play mode or disabling the component must give the cursor back,
        // otherwise you are left with an invisible cursor on the Editor UI.
        ReleaseCursor();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) return;
        if (_cursorWanted) GrabCursor();
    }

    private void LateUpdate()
    {
        if (target == null || cam == null) return;

        ReadLook();
        SmoothLook();
        HandleZoom();
        HandleShoulder();
        HandleAutoAlign();

        // --- pivot ---
        Vector3 pivot = Pivot();
        SmoothPivot(pivot);

        // --- lock framing ---
        UpdateLockFraming();

        // --- orientation ---
        float pitch = _pitchSmooth - heroAnglePitch * _lockBlend * HeroAngleWeight();
        Quaternion rotation = Quaternion.Euler(pitch, _yawSmooth, 0f);

        // --- position ---
        Vector3 aimPivot = LockPivot(_pivotSmooth);
        float dist = LockDistance(_currentDistance);

        Vector3 wanted = aimPivot
                       - rotation * Vector3.forward * dist
                       + rotation * Vector3.right * _currentShoulder;

        wanted = ResolveCollision(aimPivot, wanted);

        // --- shake ---
        if (_shakeAmount > 0.0001f)
        {
            wanted += (Vector3)(Random.insideUnitCircle * _shakeAmount) * 0.5f;
            _shakeAmount = Mathf.Max(0f, _shakeAmount - _shakeDecay * Time.deltaTime);
        }

        cam.transform.SetPositionAndRotation(wanted, rotation);

        UpdateFov();
    }

    // ------------------------------------------------------------------
    //  setup resolution
    // ------------------------------------------------------------------

    /// <summary>
    /// Finds the player even if this camera is not its direct child.
    /// Handles: camera parented to player, camera parented to a holder object,
    /// camera loose in the scene.
    /// </summary>
    private void ResolveTarget()
    {
        if (target != null) return;

        // Walk up our own parents looking for the script that identifies a player.
        Transform t = transform;
        while (t != null)
        {
            var found = t.GetComponent<PlayerFacing>();
            if (found != null) { target = t; return; }
            t = t.parent;
        }

        // Not in our branch of the hierarchy — take whatever player exists.
        var any = FindAnyObjectByType<PlayerFacing>();
        if (any != null) target = any.transform;
    }

    private void ResolveCamera()
    {
        if (cam != null) return;
        cam = GetComponent<Camera>();
        if (cam == null) cam = GetComponentInChildren<Camera>();
        if (cam == null) cam = Camera.main;
    }

    /// <summary>
    /// Beginner-friendly diagnostics. These are the setup mistakes that silently
    /// produce a camera that will not move or that feels broken.
    /// </summary>
    private void ValidateSetup()
    {
        if (target == null)
        {
            Debug.LogError("[Camera] Target is empty and no PlayerFacing was found. " +
                           "Drag your Player object into the Target field.", this);
            return;
        }

        if (cam == null)
        {
            Debug.LogError("[Camera] No Camera assigned and none found. " +
                           "Drag the Camera into the Cam field.", this);
            return;
        }

        if (cam.transform == transform && GetComponent<Camera>() == null)
            Debug.LogError("[Camera] ThirdPersonCamera is on a different object than the Camera.", this);

        Vector3 s = target.lossyScale;
        if (Mathf.Abs(s.x - 1f) > 0.01f || Mathf.Abs(s.y - 1f) > 0.01f || Mathf.Abs(s.z - 1f) > 0.01f)
            Debug.LogWarning($"[Camera] The player's scale is {s}, not (1,1,1). " +
                             "CharacterController does not support scaled transforms — " +
                             "it will move at the wrong speed and pass through walls.", target);

        if (target.GetComponent<CharacterController>() == null)
            Debug.LogWarning("[Camera] The player has no CharacterController. " +
                             "PlayerFacing needs one to move.", target);

        if (target.GetComponent<PlayerFacing>() == null)
            Debug.LogWarning("[Camera] The player has no PlayerFacing component — " +
                             "WASD will do nothing.", target);

        var bodyCollider = target.GetComponentInChildren<CapsuleCollider>(true);
        if (bodyCollider != null && bodyCollider.gameObject != target.gameObject)
            Debug.LogWarning("[Camera] The capsule body still has a CapsuleCollider. " +
                             "It fights the CharacterController — remove it.", bodyCollider);
    }

    // ------------------------------------------------------------------
    //  input
    // ------------------------------------------------------------------

    private void ReadLook()
    {
        // Mouse deltas still arrive while the cursor is free. Reading them then would
        // spin the camera while you are moving the pointer around the Editor.
        if (!LookActive)
        {
            _timeSinceLook += Time.deltaTime;
            UpdateShoulderTarget();
            HandleCursorInput();
            return;
        }

        Vector2 look = InputCompat.Look();
        Vector2 stick = InputCompat.LookGamepad();

        bool usedMouse = look.sqrMagnitude > 0.0001f;
        bool usedStick = stick.sqrMagnitude > 0.0001f;

        if (usedMouse || usedStick) _timeSinceLook = 0f;
        else _timeSinceLook += Time.deltaTime;

        // Mouse is a delta already: it is per-frame movement, so no deltaTime.
        _yaw += look.x * sensitivity;
        _pitch -= look.y * sensitivity;

        // Stick is a held direction: it must be scaled by deltaTime to be frame-rate safe.
        _yaw += stick.x * stickSensitivity * Time.deltaTime;
        _pitch -= stick.y * stickSensitivity * Time.deltaTime;

        _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

        UpdateShoulderTarget();
        HandleCursorInput();
    }

    private void UpdateShoulderTarget()
    {
        if (rightMouseSwapsShoulder && InputCompat.RightHeld())
            _shoulderTarget = -shoulderOffset;
        else
            _shoulderTarget = shoulderOffset;
    }

    private void HandleCursorInput()
    {
        if (InputCompat.EscapePressed()) ReleaseCursor();
        // A click on a menu button must not grab the cursor away from the menu.
        if (clickToRecapture && InputCompat.ClickPressed() && !IsPointerOverUI()) GrabCursor();
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void SmoothLook()
    {
        if (stiffness <= 0.0001f)
        {
            // WELDED: the camera is exactly where the mouse put it, this frame.
            _yawSmooth = _yaw;
            _pitchSmooth = _pitch;
            return;
        }

        float t = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.001f, stiffness));
        _yawSmooth = Mathf.LerpAngle(_yawSmooth, _yaw, t);
        _pitchSmooth = Mathf.Lerp(_pitchSmooth, _pitch, t);
    }

    private void HandleZoom()
    {
        float scroll = InputCompat.Scroll();
        if (Mathf.Abs(scroll) > 0.001f)
            _desiredDistance = Mathf.Clamp(_desiredDistance - scroll,
                                           minDistance, maxDistance);

        _currentDistance = Mathf.Lerp(_currentDistance, _desiredDistance,
                                      1f - Mathf.Exp(-zoomSharpness * Time.deltaTime));
    }

    private void HandleShoulder()
    {
        _currentShoulder = Mathf.Lerp(_currentShoulder, _shoulderTarget,
            1f - Mathf.Exp(-shoulderSharpness * Time.deltaTime));
    }

    /// <summary>After a quiet moment, drift back behind the player while they are moving.</summary>
    private void HandleAutoAlign()
    {
        if (!autoAlign || target == null) return;
        if (_timeSinceLook < alignDelay) return;
        if (_facing != null && _facing.Speed01 < alignMinSpeed) return;

        float wantedYaw = target.eulerAngles.y;
        _yaw = Mathf.LerpAngle(_yaw, wantedYaw,
                               1f - Mathf.Exp(-alignSharpness * Time.deltaTime));
    }

    // ------------------------------------------------------------------
    //  lock framing
    // ------------------------------------------------------------------

    /// <summary>
    /// Blends the camera between explore framing and lock framing.
    /// Also pulls the pivot up to the target's centre of mass and grows the
    /// distance with the target's height, so a 25 m colossus fits in frame.
    /// </summary>
    private void UpdateLockFraming()
    {
        bool locked = lockTarget != null;
        float goal = locked ? 1f : 0f;

        if (lockBlendTime <= 0.001f) _lockBlend = goal;
        else _lockBlend = Mathf.MoveTowards(_lockBlend, goal, Time.deltaTime / lockBlendTime);

        if (!locked) return;

        if (_lockCollider == null || _lockCollider.transform != lockTarget)
            _lockCollider = lockTarget.GetComponentInParent<Collider>();

        // Cache the target's height from its bounds, falling back to 2 m.
        _lockTargetHeight = _lockCollider != null
            ? Mathf.Max(0.5f, _lockCollider.bounds.size.y)
            : 2f;
    }

    /// <summary>0 = target is player-sized, 1 = target dwarfs the player.</summary>
    private float HeroAngleWeight()
    {
        if (lockTarget == null) return 0f;
        float playerHeight = 2f;
        float ratio = _lockTargetHeight / Mathf.Max(0.5f, playerHeight);
        return Mathf.Clamp01((ratio - 1f) / Mathf.Max(0.01f, heroAngleHeightRatio - 1f));
    }

    /// <summary>Where the camera should look while locked: the target's centre of mass.</summary>
    private Vector3 LockPivot(Vector3 playerPivot)
    {
        if (lockTarget == null || _lockCollider == null) return playerPivot;

        Bounds b = _lockCollider.bounds;
        Vector3 aim = b.center + Vector3.up * (b.size.y * 0.5f * lockAimBias);
        return Vector3.Lerp(playerPivot, aim, _lockBlend);
    }

    /// <summary>How far back the camera should sit while locked.</summary>
    private float LockDistance(float exploreDistance)
    {
        if (lockTarget == null) return exploreDistance;

        float d = exploreDistance;
        if (scaleDistanceToTargetHeight)
        {
            d = Mathf.Clamp(_lockTargetHeight * heightDistanceFactor + heightDistanceBase,
                            minDistance, maxLockDistance);
        }

        return Mathf.Lerp(exploreDistance, d, _lockBlend);
    }

    // ------------------------------------------------------------------
    //  geometry
    // ------------------------------------------------------------------

    private Vector3 Pivot()
    {
        float height = lookHeight + (_crouching ? -0.45f : 0f);
        return target.position + Vector3.up * height;
    }

    /// <summary>
    /// Horizontal tracking is firm (so strafing does not swing the view).
    /// Vertical tracking is softer, which hides stair-steps and landing snaps.
    /// </summary>
    private void SmoothPivot(Vector3 pivot)
    {
        float speed = Time.deltaTime > 0f
            ? (target.position - _previousTargetPosition).magnitude / Time.deltaTime
            : 0f;
        _previousTargetPosition = target.position;

        // Lag only kicks in as you approach full speed.
        float speedFactor = Mathf.Clamp01(speed / 8f) * positionalLag;
        float sharpness = Mathf.Max(0.01f, followSharpness * (1f - speedFactor));

        float tHoriz = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
        float tVert = 1f - Mathf.Exp(-verticalFollowSharpness * Time.deltaTime);

        Vector3 flat = new Vector3(pivot.x, 0f, pivot.z);
        Vector3 prevFlat = new Vector3(_pivotSmooth.x, 0f, _pivotSmooth.z);
        Vector3 smoothedFlat = Vector3.Lerp(prevFlat, flat, tHoriz);

        _pivotYSmooth = Mathf.Lerp(_pivotYSmooth, pivot.y, tVert);
        _pivotSmooth = new Vector3(smoothedFlat.x, _pivotYSmooth, smoothedFlat.z);
    }

    /// <summary>
    /// Sweeps a sphere from the pivot outward. If it hits, pull the camera in to the
    /// hit point. Pulling in is instant (never clip), easing back out is smoothed.
    /// Uses a non-allocating cast so it does not create garbage every frame.
    /// </summary>
    private Vector3 ResolveCollision(Vector3 pivot, Vector3 wanted)
    {
        Vector3 dir = wanted - pivot;
        float len = dir.magnitude;
        if (len < 0.01f) return wanted;

        float allowed = len;

        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, dir.normalized,
                                               _hitBuffer, len, collisionMask,
                                               QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            if (hit.distance <= 0f) continue;               // started inside it
            if (ignoreSelf && IsSelf(hit.collider)) continue;
            if (hit.distance < nearest) nearest = hit.distance;
        }

        if (nearest < float.MaxValue)
            allowed = Mathf.Max(0.2f, nearest - 0.05f);

        if (allowed < len)
        {
            // Blocked: snap in immediately so the camera never clips.
            _blockedDistance = allowed;
        }
        else if (_blockedDistance >= 0f)
        {
            // Was blocked, now clear: ease back out instead of popping.
            _blockedDistance = Mathf.MoveTowards(
                _blockedDistance, len, collisionRecoverSharpness * Time.deltaTime);
            if (_blockedDistance >= len) _blockedDistance = -1f;
        }

        float finalLength = _blockedDistance >= 0f
            ? Mathf.Min(allowed, _blockedDistance)
            : allowed;

        return pivot + dir.normalized * finalLength;
    }

    private bool IsSelf(Collider other)
    {
        if (other == null || target == null) return false;
        if (other.transform == target) return true;
        if (other.transform.IsChildOf(target)) return true;

        if (_selfColliders != null)
        {
            for (int i = 0; i < _selfColliders.Length; i++)
                if (_selfColliders[i] == other) return true;
        }
        return false;
    }

    private void UpdateFov()
    {
        if (cam == null) return;

        float targetFov = baseFov;
        if (_facing != null && sprintFovKick > 0f)
        {
            // Only widen past walking speed, so normal movement does not pulse the FOV.
            float sprintOnly = Mathf.Clamp01((_facing.Speed01 - 0.65f) / 0.35f);
            targetFov += sprintFovKick * sprintOnly;
        }

        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov,
                                     1f - Mathf.Exp(-fovSharpness * Time.deltaTime));
    }

    // ------------------------------------------------------------------
    //  public API
    // ------------------------------------------------------------------

    /// <summary>Called by PlayerFacing when crouch is toggled.</summary>
    public void SetCrouch(bool crouching) => _crouching = crouching;

    /// <summary>Shake the camera. Amount is roughly metres of displacement.</summary>
    public void Shake(float amount, float duration = 0.2f)
    {
        _shakeAmount = Mathf.Max(_shakeAmount, amount);
        _shakeDecay = amount / Mathf.Max(0.05f, duration);
    }

    /// <summary>Snap the yaw so the camera looks at a world direction.</summary>
    public void SetYaw(float yaw) { _yaw = yaw; _yawSmooth = yaw; }

    /// <summary>Snap the pitch immediately.</summary>
    public void SetPitch(float pitch)
    {
        _pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        _pitchSmooth = _pitch;
    }

    /// <summary>Frames without lag — useful right after a teleport.</summary>
    public void SnapToTarget()
    {
        if (target == null) return;
        _pivotSmooth = Pivot();
        _pivotYSmooth = _pivotSmooth.y;
        _previousTargetPosition = target.position;
        _yawSmooth = _yaw;
        _pitchSmooth = _pitch;
        _blockedDistance = -1f;
        _currentDistance = _desiredDistance;
    }

    public void GrabCursor()
    {
        _cursorWanted = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ReleaseCursor()
    {
        _cursorWanted = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    /// <summary>Snap the look to horizontal-ish default (20 degrees down).</summary>
    public void ResetPitch()
    {
        _pitch = 20f;
        _pitchSmooth = _pitch;
    }

    /// <summary>Right-click the component header -> Reset restores sane defaults.</summary>
    private void Reset()
    {
        stiffness = 0f;
        sensitivity = 2.2f;
        autoAlign = false;
        _pitch = 20f;
        _pitchSmooth = _pitch;
    }
}
