using UnityEngine;

/// <summary>
/// Moves and turns the player capsule, with the feel of a modern third-person game.
///
/// MOVEMENT
///   · WASD, relative to where the camera is looking
///   · Acceleration and deceleration (no instant starts/stops)
///   · The capsule turns to face its movement direction
///   · Shift sprints, Alt walks slowly, Ctrl crouches
///
/// JUMPING
///   · Space jumps, with variable height (hold Space to go higher)
///   · Coyote time — you can still jump just after walking off a ledge
///   · Jump buffering — pressing Space slightly before landing still jumps
///   · Jumping while crouched stands you up first, then launches
///
/// Uses a CharacterController, so it does not need a Rigidbody and will not tip over.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerFacing : MonoBehaviour
{
    [Header("Speeds (m/s)")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 8f;
    [Tooltip("Held with Alt. Good for picking your way along ledges.")]
    public float slowWalkSpeed = 2f;
    public float crouchSpeed = 2.5f;

    [Header("Feel")]
    [Tooltip("How fast you reach full speed. Higher = snappier.")]
    public float acceleration = 22f;
    [Tooltip("How fast you stop. Higher = less slide.")]
    public float deceleration = 26f;
    [Tooltip("How fast the capsule rotates to face its movement, in degrees/sec.")]
    public float turnSpeed = 720f;

    [Tooltip("ON: the capsule always faces where the camera looks — Minecraft-style strafing, " +
             "zero turn delay. OFF: it turns to face the direction it is travelling — " +
             "third-person style, feels more physical.")]
    public bool faceCameraYaw = false;

    [Header("Jump")]
    public float jumpHeight = 1.4f;
    [Tooltip("Extra gravity while rising and not holding Space — gives a short tap a short jump.")]
    public float lowJumpMultiplier = 2.4f;
    [Tooltip("Extra gravity while falling — makes the descent feel weighty.")]
    public float fallMultiplier = 1.7f;
    public float gravity = -22f;

    [Tooltip("Grace period after leaving a ledge during which Space still jumps.")]
    public float coyoteTime = 0.12f;
    [Tooltip("Pressing Space this long before landing still counts.")]
    public float jumpBufferTime = 0.14f;

    [Header("Crouch")]
    public float standHeight = 2f;
    public float crouchHeight = 1.2f;
    [Tooltip("How fast the collider changes height. The VISUAL capsule follows automatically " +
             "via PlayerBody, so this is the only place crouch smoothness is controlled.")]
    public float crouchResizeSpeed = 12f;
    [Tooltip("How fast the body follows the feet after a height change, in metres/sec. " +
             "Too low and fast running looks like sliding; too high and turns look jittery.")]
    public float centreFollowSpeed = 18f;

    [Header("Ground check")]
    [Tooltip("How far below the feet we look for ground.")]
    public float groundCheckDistance = 0.18f;
    [Tooltip("Layers that count as ground. Leave as Everything to start.")]
    public LayerMask groundMask = ~0;

    // --- runtime state ---
    private CharacterController _controller;
    private ThirdPersonCamera _camera;
    private PlayerCombat _combat;
    private Vector3 _horizontalVelocity;   // current x/z velocity
    private float _verticalVelocity;
    private bool _grounded;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool _crouching;

    /// <summary>
    /// The controller's bottom UNCROSSES from the transform origin every time the
    /// height changes, because center = height/2 and the transform sits at the feet.
    /// Tracking the error here and cancelling it in LateUpdate keeps the feet glued
    /// to the ground — that is the whole crouch-sinking fix.
    /// </summary>
    private float _heightOffset;

    /// <summary>The height the controller currently has, smoothed.</summary>
    private float _currentHeight;

    /// <summary>Read-only state, useful for animation or the HUD later.</summary>
    public bool IsGrounded => _grounded;
    public bool IsCrouching => _crouching;
    /// <summary>0 = still, 1 = sprinting. The camera uses this for its FOV kick.</summary>
    public float Speed01
    {
        get
        {
            float flat = new Vector3(_horizontalVelocity.x, 0f, _horizontalVelocity.z).magnitude;
            return Mathf.Clamp01(flat / Mathf.Max(0.01f, sprintSpeed));
        }
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();

        if (_controller == null)
        {
            // Without this the next line throws in Awake and Update() NEVER RUNS,
            // which looks like "WASD does nothing" with a confusing stack trace.
            Debug.LogError("[Player] PlayerFacing needs a CharacterController on the SAME object. " +
                           "Add Component -> Character Controller.", this);
            enabled = false;
            return;
        }

        _camera = FindAnyObjectByType<ThirdPersonCamera>();
        _combat = GetComponent<PlayerCombat>();

        // A pet fights for its owner, so the owner needs a team. Added automatically
        // so a fresh scene supports pet combat without any extra setup.
        if (GetComponent<Health>() == null)
        {
            var h = gameObject.AddComponent<Health>();
            h.team = Health.Team.Player;
            h.maxHealth = 100f;
        }

        // A CharacterController silently refuses a height below 2 * radius. If the
        // crouch height is under that, Unity clamps it and the body never shrinks —
        // which looks exactly like "crouch does nothing".
        float minHeight = _controller.radius * 2f;
        if (crouchHeight < minHeight)
        {
            Debug.LogWarning($"[Player] crouchHeight {crouchHeight} is under 2 x radius " +
                             $"({minHeight}). Unity clamps controller height, so crouch will " +
                             $"not visibly work. Raise crouchHeight or lower radius.", this);
        }

        _currentHeight = standHeight;
        ApplyControllerHeight(standHeight, instant: true);
    }

    private void Start()
    {
        // Dropping in from mid-air is fine, but make sure a freshly built player
        // does not spawn tens of metres above the terrain and look "stuck".
        if (!_grounded && _controller != null)
        {
            if (Physics.Raycast(transform.position + Vector3.up, Vector3.down,
                                out RaycastHit ground, 200f, groundMask,
                                QueryTriggerInteraction.Ignore))
            {
                _controller.enabled = false;
                transform.position = ground.point + Vector3.up * 0.05f;
                _controller.enabled = true;
            }
        }
    }

    private void Update()
    {
        if (_controller == null) return;

        ReadTimers();
        GroundCheck();
        HandleCrouch();

        // While dodging, PlayerCombat moves us. Movement input and turning are
        // suspended so the dash is not fought by the locomotion code.
        if (_combat != null && _combat.IsDodging)
        {
            _horizontalVelocity = Vector3.zero;
            ApplyGravity();
            return;
        }

        Move();
        ApplyGravity();
    }

    /// <summary>
    /// Runs AFTER Update, so the camera follows the already-corrected position.
    /// Cancelling the height offset here — and only here — is what stops the
    /// capsule drifting into the terrain when you crouch while running.
    /// </summary>
    private void LateUpdate()
    {
        if (_controller == null) return;

        // 1. Cancel the centre-shift caused by any height change this frame.
        //
        // This is applied EXACTLY, not smoothed. Smoothing it would mean spending
        // several frames with the capsule bottom below the feet — i.e. inside the
        // terrain — which is the bug we are fixing. The smoothness lives in
        // _currentHeight instead, which is what produces a gradual resize.
        if (Mathf.Abs(_heightOffset) > 1e-5f)
        {
            _controller.enabled = false;
            transform.position += Vector3.up * _heightOffset;
            _controller.enabled = true;
            _heightOffset = 0f;
        }

        // 2. Keep the collider's bottom exactly on the transform origin.
        Vector3 fixedCentre = new Vector3(0f, _currentHeight * 0.5f, 0f);
        if ((_controller.center - fixedCentre).sqrMagnitude > 1e-8f)
            _controller.center = fixedCentre;
    }

    // ---------------- input timers ----------------

    private void ReadTimers()
    {
        if (InputCompat.JumpPressed()) _jumpBufferTimer = jumpBufferTime;
        else _jumpBufferTimer -= Time.deltaTime;
    }

    private void GroundCheck()
    {
        _grounded = _controller.isGrounded || RaycastGround();

        // do not let the vertical probe fight a rising player: while moving up we
        // are airborne by definition, and isGrounded can report true for one frame
        // after takeoff.
        if (_grounded && _verticalVelocity > 0.01f) _grounded = false;

        if (_grounded) _coyoteTimer = coyoteTime;
        else _coyoteTimer -= Time.deltaTime;
    }

    /// <summary>
    /// Fires a ray from the controller's centre down past the feet.
    ///
    /// A SINGLE CENTRE RAY misses the ground when you stand on an edge or a
    /// stair lip — the same flaw that makes a character hover for a frame and
    /// lose a jump. So we fire one ray in the middle plus four in a small ring,
    /// and treat any hit as grounded.
    ///
    /// The ring radius is deliberately smaller than the controller radius:
    /// it must stay inside the collider footprint, or the character detects
    /// ground it is really standing beside.
    /// </summary>
    private bool RaycastGround()
    {
        Vector3 centre = transform.position + _controller.center;
        float halfHeight = Mathf.Max(_controller.height * 0.5f, _controller.radius);
        float reach = halfHeight + groundCheckDistance;

        // Centre ray first: cheap, and the common case.
        if (Physics.Raycast(centre, Vector3.down, reach, groundMask,
                            QueryTriggerInteraction.Ignore))
            return true;

        // Ring of probes to catch edges, stair lips and steep lips.
        float ringRadius = Mathf.Max(0.05f, _controller.radius * 0.85f);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f;
            Vector3 offset = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f,
                                         Mathf.Sin(a * Mathf.Deg2Rad)) * ringRadius;

            if (Physics.Raycast(centre + offset, Vector3.down, reach, groundMask,
                                QueryTriggerInteraction.Ignore))
                return true;
        }

        return false;
    }

    // ---------------- crouch ----------------

    /// <summary>
    /// Changes the controller height while keeping the FEET on the ground.
    ///
    /// This is the core of the fix. `center` is measured from the transform, and the
    /// transform sits at the feet, so `center.y` must always equal `height / 2`.
    /// When height shrinks by 0.8 the bottom of the capsule would end up 0.4 m BELOW
    /// the feet — which is the capsule sinking through the terrain you saw. So every
    /// resize moves the transform up (or down) by the same amount to compensate.
    /// </summary>
    private void ApplyControllerHeight(float newHeight, bool instant)
    {
        newHeight = Mathf.Max(newHeight, _controller.radius * 2f);

        float oldBottom = _controller.center.y - _controller.height * 0.5f;

        _controller.height = newHeight;
        _controller.center = new Vector3(0f, newHeight * 0.5f, 0f);

        float newBottom = _controller.center.y - _controller.height * 0.5f;

        // delta > 0 means the capsule bottom dropped; lift the transform to cancel it.
        float delta = oldBottom - newBottom;

        if (instant)
        {
            _controller.enabled = false;
            transform.position += Vector3.up * delta;
            _controller.enabled = true;
        }
        else
        {
            // Defer the correction to LateUpdate, where moving the transform cannot
            // be overwritten by Movement or interrupted by the collision solver.
            _heightOffset += delta;
        }
    }

    private void HandleCrouch()
    {
        bool wantsCrouch = InputCompat.CrouchHeld();

        // Releasing Ctrl does not always mean you stand: a low ceiling keeps you down.
        if (!wantsCrouch && _crouching && !HasHeadroom())
            wantsCrouch = true;

        float target = wantsCrouch ? crouchHeight : standHeight;

        if (!Mathf.Approximately(_currentHeight, target))
        {
            _currentHeight = Mathf.MoveTowards(
                _currentHeight, target, crouchResizeSpeed * Time.deltaTime);

            ApplyControllerHeight(_currentHeight, instant: false);
        }

        if (wantsCrouch != _crouching)
        {
            _crouching = wantsCrouch;
            if (_camera != null) _camera.SetCrouch(_crouching);
        }
    }

    /// <summary>
    /// Is there room to be standHeight tall? Casts a sphere the width of the
    /// CONTROLLER upward from its top — so a low doorway blocks you at the exact
    /// point you would collide, not at the width of the visible mesh.
    /// </summary>
    private bool HasHeadroom()
    {
        float bottom = _controller.center.y - _controller.height * 0.5f;
        Vector3 origin = transform.position + Vector3.up * (bottom + _controller.radius);
        float distance = (standHeight - _controller.height) + 0.02f;

        if (distance <= 0.02f) return true;   // already tall enough

        return !Physics.SphereCast(origin, _controller.radius * 0.95f, Vector3.up,
                                   out _, distance, groundMask,
                                   QueryTriggerInteraction.Ignore);
    }

    // ---------------- movement ----------------

    private void Move()
    {
        Vector2 input = InputCompat.Move();
        if (input.sqrMagnitude > 1f) input.Normalize();

        float targetSpeed = CurrentTargetSpeed();

        // Camera-relative direction: "W" is always away from the camera.
        float yaw = _camera != null ? _camera.Yaw : transform.eulerAngles.y;
        Quaternion basis = Quaternion.Euler(0f, yaw, 0f);
        Vector3 desired = basis * new Vector3(input.x, 0f, input.y);
        if (desired.sqrMagnitude > 1f) desired.Normalize();

        Vector3 targetVelocity = desired * targetSpeed;

        // Accelerate toward the target velocity, decelerate when there is no input.
        float rate = desired.sqrMagnitude > 0.0001f ? acceleration : deceleration;
        _horizontalVelocity = Vector3.MoveTowards(
            _horizontalVelocity, targetVelocity, rate * Time.deltaTime);

        _controller.Move(_horizontalVelocity * Time.deltaTime);

        Turn(yaw);
    }

    /// <summary>
    /// Two ways to orient the capsule:
    ///   faceCameraYaw ON  — weld the body to the camera yaw (Minecraft). Instant, no lag.
    ///   faceCameraYaw OFF — rotate toward the travel direction (third-person). Physical.
    /// </summary>
    private void Turn(float cameraYaw)
    {
        // Locked on: face the target, always. Strafing looks right, movement is free.
        if (_combat != null)
        {
            float? overrideYaw = _combat.FacingYawOverride();
            if (overrideYaw.HasValue)
            {
                Quaternion locked = Quaternion.Euler(0f, overrideYaw.Value, 0f);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, locked, turnSpeed * 2f * Time.deltaTime);
                return;
            }
        }

        if (faceCameraYaw)
        {
            transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
            return;
        }

        Vector3 flat = new Vector3(_horizontalVelocity.x, 0f, _horizontalVelocity.z);
        if (flat.sqrMagnitude > 0.02f)
        {
            Quaternion wanted = Quaternion.LookRotation(flat.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, wanted, turnSpeed * Time.deltaTime);
        }
    }

    private float CurrentTargetSpeed()
    {
        float speed;

        if (_crouching) speed = crouchSpeed;
        else if (InputCompat.WalkHeld()) speed = slowWalkSpeed;
        else if (InputCompat.ShiftHeld() && !IsLocked) speed = sprintSpeed;
        else speed = walkSpeed;

        // Locked-on combat is slower and has no sprint.
        if (_combat != null) speed *= _combat.SpeedMultiplier;

        return speed;
    }

    private bool IsLocked => _combat != null && _combat.IsLocked;

    // ---------------- gravity & jump ----------------

    private void ApplyGravity()
    {
        if (_grounded)
        {
            if (_verticalVelocity < 0f) _verticalVelocity = -2f;   // stick to slopes

            bool canJump = _coyoteTimer > 0f && _jumpBufferTimer > 0f;

            // Crouched jumps stand you up first. If there is genuinely no headroom,
            // the jump is refused rather than launched from a 1.2 m capsule — that
            // is what made jumps feel weak and sometimes clip through low ceilings.
            if (canJump && _crouching)
            {
                if (HasHeadroom())
                {
                    // Stand up in the same frame, then launch at full height.
                    _currentHeight = standHeight;
                    ApplyControllerHeight(standHeight, instant: false);
                    _crouching = false;
                    if (_camera != null) _camera.SetCrouch(false);
                }
                else
                {
                    canJump = false;   // genuinely no room overhead
                }
            }

            if (canJump)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _grounded = false;
            }
        }
        else
        {
            float extra = 1f;
            if (_verticalVelocity > 0f && !InputCompat.JumpHeld()) extra = lowJumpMultiplier;
            else if (_verticalVelocity < 0f) extra = fallMultiplier;

            _verticalVelocity += gravity * extra * Time.deltaTime;
        }

        _controller.Move(Vector3.up * _verticalVelocity * Time.deltaTime);
    }

    /// <summary>Teleport the player to a position (feet). Clears velocity.</summary>
    public void Teleport(Vector3 position, float facingYaw = 0f)
    {
        _controller.enabled = false;
        transform.position = position;
        transform.rotation = Quaternion.Euler(0f, facingYaw, 0f);
        _controller.enabled = true;

        _horizontalVelocity = Vector3.zero;
        _verticalVelocity = 0f;
        _heightOffset = 0f;

        // Without this the camera would slide across the whole map to catch up.
        if (_camera != null)
        {
            _camera.SetYaw(facingYaw);
            _camera.SnapToTarget();
        }
    }
}
