using UnityEngine;

/// <summary>
/// Holds the combat state: what we are locked onto, and whether we are mid-dodge.
///
/// This exists as its own component for one reason: the player AND the camera both
/// need to know these things, and neither should own them. The camera reads Locked,
/// the player reads IsDodging, and the two never argue.
///
/// CONTROLS
///   Tab            lock on / release
///   Right mouse    dodge
///
/// Put this on the Player. It finds the camera, the creature health and the
/// CharacterController itself.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Lock-on")]
    [Tooltip("Enemies are found by looking for a Health component on other teams.")]
    public LayerMask enemyMask = ~0;

    [Tooltip("How far away a target can be locked.")]
    public float lockRadius = 18f;

    [Tooltip("You must be roughly facing it. 70 degrees each side.")]
    [Range(10f, 180f)] public float snapAngle = 70f;

    [Tooltip("Lose the lock past this distance. Keep it above lockRadius for hysteresis, " +
             "so walking backwards does not spam-release.")]
    public float breakDistance = 22f;

    [Tooltip("Seconds of no line of sight before the lock breaks.")]
    public float lossOfSightGrace = 1.5f;

    [Tooltip("After a target dies, wait this long before auto-selecting the next one.")]
    public float retargetGrace = 0.25f;

    [Header("Dodge")]
    [Tooltip("How far the dash travels.")]
    public float dodgeDistance = 4.5f;

    [Tooltip("How long the dash lasts. Distance / duration = speed.")]
    public float dodgeDuration = 0.25f;

    [Tooltip("Seconds of invulnerability, starting this long after the press.")]
    public float dodgeIFrameStart = 0.05f;
    public float dodgeIFrameDuration = 0.25f;

    [Tooltip("Seconds after a dodge ends before another can start.")]
    public float dodgeCooldown = 0.35f;

    [Tooltip("Input delay we forgive. Generous on purpose — dodge is defensive.")]
    public float dodgeBuffer = 0.2f;

    [Header("Camera hooks")]
    [Tooltip("While locked, the camera pulls back to this distance.")]
    public float combatDistance = 6.5f;
    [Tooltip("and tightens the shoulder offset to this.")]
    public float combatShoulder = 0.35f;

    [Header("Reports")]
    public bool logStateChanges = true;

    // --- runtime ---
    private CharacterController _controller;
    private ThirdPersonCamera _camera;
    private PlayerFacing _facing;
    private Health _selfHealth;

    private Transform _target;
    private Health _targetHealth;
    private float _timeWithoutSight;
    private float _dodgeBufferedAt = -99f;
    private bool _dodging;
    private float _dodgeElapsed;
    private Vector3 _dodgeDirection;
    private float _nextDodgeAllowed;

    // saved explore-mode camera values so we can restore them
    private float _savedDistance = -1f;
    private float _savedShoulder = -1f;

    public bool IsLocked => _target != null;
    public Transform Target => _target;
    public bool IsDodging => _dodging;

    /// <summary>True during the invulnerability window.</summary>
    public bool IsInvulnerable =>
        _dodging &&
        _dodgeElapsed >= dodgeIFrameStart &&
        _dodgeElapsed <= dodgeIFrameStart + dodgeIFrameDuration;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _facing = GetComponent<PlayerFacing>();
        _camera = FindAnyObjectByType<ThirdPersonCamera>();
        _selfHealth = GetComponent<Health>();
    }

    private void Update()
    {
        HandleLockInput();
        ValidateLock();
        HandleDodgeInput();
        TickDodge();
    }

    // ------------------------------------------------------------------
    //  lock-on
    // ------------------------------------------------------------------

    private void HandleLockInput()
    {
        if (!InputCompat.LockPressed()) return;

        if (IsLocked) ReleaseLock();
        else AcquireLock();
    }

    private void AcquireLock()
    {
        Transform best = FindBestTarget();
        if (best == null)
        {
            if (logStateChanges) Debug.Log("[Combat] Nothing to lock onto in front of you.");
            return;
        }

        _target = best;
        _targetHealth = best.GetComponentInParent<Health>();
        _timeWithoutSight = 0f;

        ApplyCombatCamera();

        if (logStateChanges) Debug.Log("[Combat] Locked: " + best.name);
    }

    private void ReleaseLock()
    {
        if (logStateChanges && _target != null) Debug.Log("[Combat] Lock released.");
        _target = null;
        _targetHealth = null;
        RestoreExploreCamera();
    }

    /// <summary>Nearest enemy inside the cone, with line of sight, on another team.</summary>
    private Transform FindBestTarget()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, lockRadius,
                                                enemyMask, QueryTriggerInteraction.Ignore);

        Transform best = null;
        float bestScore = float.MaxValue;
        Vector3 eye = transform.position + Vector3.up * 1.4f;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (!IsEnemy(col)) continue;

            Transform t = col.transform;
            Vector3 to = t.position - eye;
            Vector3 flat = new Vector3(to.x, 0f, to.z);

            float angle = Vector3.Angle(transform.forward, flat);
            if (angle > snapAngle) continue;

            // Blind targets are not lockable.
            if (!HasLineOfSight(eye, col)) continue;

            // Prefer what you are pointing at, then what is nearest.
            float score = flat.magnitude + angle * 0.15f;
            if (score < bestScore) { bestScore = score; best = t; }
        }

        return best;
    }

    private bool IsEnemy(Collider col)
    {
        var h = col.GetComponentInParent<Health>();
        if (h == null || !h.IsAlive) return false;
        if (_selfHealth != null && h.team == _selfHealth.team) return false;
        return true;
    }

    private bool HasLineOfSight(Vector3 eye, Collider target)
    {
        Vector3 point = target.bounds.center;

        if (Physics.Linecast(eye, point, out RaycastHit hit, enemyMask,
                             QueryTriggerInteraction.Ignore))
        {
            // Blocked by something that is not the target itself.
            return hit.collider == target || hit.collider.transform.IsChildOf(target.transform);
        }
        return true;
    }

    private void ValidateLock()
    {
        if (_target == null) return;

        // Target died.
        if (_targetHealth != null && !_targetHealth.IsAlive)
        {
            if (logStateChanges) Debug.Log("[Combat] Target down.");
            _target = null;
            _targetHealth = null;
            Invoke(nameof(TryAutoRetarget), retargetGrace);
            return;
        }

        // Walked too far. Hysteresis: breakDistance > lockRadius.
        float d = Vector3.Distance(transform.position, _target.position);
        if (d > breakDistance) { ReleaseLock(); return; }

        // Lost sight. Grace period so a boss ducking behind a pillar does not drop it.
        Vector3 eye = transform.position + Vector3.up * 1.4f;
        var col = _target.GetComponentInParent<Collider>();

        bool visible = col != null ? HasLineOfSight(eye, col) : true;
        if (visible) _timeWithoutSight = 0f;
        else
        {
            _timeWithoutSight += Time.deltaTime;
            if (_timeWithoutSight > lossOfSightGrace) ReleaseLock();
        }
    }

    private void TryAutoRetarget()
    {
        Transform next = FindBestTarget();
        if (next == null) { RestoreExploreCamera(); return; }

        _target = next;
        _targetHealth = next.GetComponentInParent<Health>();
        _timeWithoutSight = 0f;
        ApplyCombatCamera();

        if (logStateChanges) Debug.Log("[Combat] Retargeted: " + next.name);
    }

    private void ApplyCombatCamera()
    {
        if (_camera == null) return;

        if (_savedDistance < 0f)
        {
            _savedDistance = _camera.distance;
            _savedShoulder = _camera.shoulderOffset;
        }

        _camera.lockTarget = _target;   // framing, distance scaling, hero angle
        _camera.distance = combatDistance;
        _camera.shoulderOffset = combatShoulder;
        _camera.autoAlign = false;      // a locked camera must never rotate by itself
    }

    private void RestoreExploreCamera()
    {
        if (_camera == null || _savedDistance < 0f) return;

        _camera.lockTarget = null;
        _camera.distance = _savedDistance;
        _camera.shoulderOffset = _savedShoulder;
        _savedDistance = -1f;
    }

    // ------------------------------------------------------------------
    //  dodge
    // ------------------------------------------------------------------

    private void HandleDodgeInput()
    {
        if (InputCompat.DodgePressed()) _dodgeBufferedAt = Time.time;

        if (Time.time - _dodgeBufferedAt > dodgeBuffer) return;   // buffer expired
        if (_dodging) return;
        if (Time.time < _nextDodgeAllowed) return;
        if (_controller == null || !_controller.enabled) return;

        StartDodge();
    }

    private void StartDodge()
    {
        _dodging = true;
        _dodgeElapsed = 0f;
        _dodgeBufferedAt = -99f;
        _dodgeDirection = DodgeDirection();

        if (logStateChanges) Debug.Log("[Combat] Dodge.");
    }

    /// <summary>
    /// Input direction if the player is holding one; otherwise straight backward
    /// (away from the target when locked, away from facing when not).
    /// </summary>
    private Vector3 DodgeDirection()
    {
        Vector2 input = InputCompat.Move();

        if (input.sqrMagnitude > 0.04f)
        {
            float yaw = _camera != null ? _camera.Yaw : transform.eulerAngles.y;
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);
            return dir.normalized;
        }

        if (_target != null)
        {
            Vector3 away = transform.position - _target.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.001f) return away.normalized;
        }

        return -transform.forward;
    }

    private void TickDodge()
    {
        if (!_dodging) return;

        _dodgeElapsed += Time.deltaTime;

        if (_dodgeElapsed >= dodgeDuration)
        {
            _dodging = false;
            _nextDodgeAllowed = Time.time + dodgeCooldown;
            return;
        }

        // Constant-speed dash. CharacterController.Move handles slopes and walls.
        float speed = dodgeDistance / Mathf.Max(0.01f, dodgeDuration);
        _controller.Move(_dodgeDirection * speed * Time.deltaTime);
    }

    // ------------------------------------------------------------------
    //  what the camera and player ask
    // ------------------------------------------------------------------

    /// <summary>Movement speed multiplier — combat is slower and has no sprint.</summary>
    public float SpeedMultiplier => IsLocked ? 0.7f : 1f;

    /// <summary>Yaw the body should face. Locked means face the target, not the travel direction.</summary>
    public float? FacingYawOverride()
    {
        if (_target == null) return null;

        Vector3 to = _target.position - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return null;

        return Quaternion.LookRotation(to.normalized, Vector3.up).eulerAngles.y;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, lockRadius);

        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, breakDistance);

        if (_target != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position + Vector3.up * 1.4f,
                            _target.GetComponent<Collider>() != null
                                ? _target.GetComponent<Collider>().bounds.center
                                : _target.position);
        }
    }
}
