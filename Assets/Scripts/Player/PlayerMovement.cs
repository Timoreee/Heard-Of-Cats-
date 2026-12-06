using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(PlayerManager))]
public class PlayerMovement : MonoBehaviour
{
    // For a short moment after jumping, ignore the ground so the cat
    // isn't counted as "grounded" while it's still leaving the floor.
    private const float GroundIgnoreAfterJump = 0.1f;
    private const float GroundCheckSkin = 0.05f;

    [Header("References")]
    [SerializeField] private Transform _playerGroundPosition;
    [SerializeField] private Transform _cameraTransform;

    [Header("Move")]
    [SerializeField] private float _speed = 10f;
    [SerializeField] private float _acceleration = 60f;
    [SerializeField] private float _deceleration = 80f;
    [SerializeField] private float _turnSpeed = 720f;

    [Header("Air Control")]
    [Tooltip("Acceleration multiplier in the air. Lower = jumps feel more committed.")]
    [SerializeField, Range(0f, 1f)] private float _airAccelerationMultiplier = 0.65f;
    [Tooltip("Deceleration multiplier in the air with no input. Lower = keeps more momentum.")]
    [SerializeField, Range(0f, 1f)] private float _airDecelerationMultiplier = 0.3f;

    [Header("Sprinting")]
    [SerializeField] private float _sprintSpeed = 15f;
    [SerializeField] private float _sprintDuration = 10f;
    [SerializeField] private float _sprintRecharge = 1f;

    [Header("Ground Check")]
    [Tooltip("Keep this a little smaller than the cat's collider radius.")]
    [SerializeField] private float _groundCheckRadius = 0.25f;
    [Tooltip("How far below the feet still counts as standing on something.")]
    [SerializeField] private float _groundDistance = 0.2f;
    [SerializeField] private LayerMask _groundLayer;

    [Header("Slopes")]
    [Tooltip("Slopes up to this angle are walkable. Steeper slopes make the cat slide.")]
    [SerializeField, Range(0f, 89f)] private float _maxWalkAngle = 35f;
    [Tooltip("How fast the cat speeds up when sliding down a steep slope.")]
    [SerializeField] private float _slideAcceleration = 25f;
    [SerializeField] private float _maxSlideSpeed = 18f;
    [Tooltip("How much the player can steer sideways while sliding (0 = no steering).")]
    [SerializeField] private float _slideSteerAcceleration = 15f;
    [Tooltip("Sideways push away from the slope when jumping off a slide.")]
    [SerializeField] private float _slideJumpPush = 5f;

    // Gravity values are multipliers: 1 = normal gravity, 2 = twice as strong.
    [Header("Jump")]
    [SerializeField] private float _jumpSpeed = 8f;
    [Tooltip("How long after walking off a ledge you can still jump.")]
    [SerializeField] private float _coyoteTime = 0.12f;
    [Tooltip("How early before landing a jump press still counts.")]
    [SerializeField] private float _jumpBufferTime = 0.12f;
    [Tooltip("Gravity while rising and holding jump")]
    [SerializeField] private float _baseGravity = 1f;
    [Tooltip("Gravity after letting go of jump (for short hops)")]
    [SerializeField] private float _earlyJumpGravity = 2f;
    [Tooltip("Gravity while falling")]
    [SerializeField] private float _fallingGravity = 2.5f;
    [Tooltip("Vertical speed below which the jump counts as being at its peak.")]
    [SerializeField] private float _apexThreshold = 1.5f;
    [Tooltip("Gravity at the peak while holding jump. Below 1 = a brief floaty hang.")]
    [SerializeField] private float _apexGravity = 0.5f;
    [Tooltip("Fastest the player can fall (0 = no limit)")]
    [SerializeField] private float _fallSpeedCap = 20f;

    [Header("Dash")]
    [SerializeField] private float _dashSpeed = 20f;
    [SerializeField] private float _dashLength = 0.15f;
    [SerializeField] private float _dashCooldown = 0.5f;

    // Hook these up to sounds, particles and animations.
    public event Action OnJumped;
    public event Action<float> OnLanded; // passes how fast the cat was falling

    public bool IsGrounded => _isGrounded;
    public bool IsSliding => _isSliding;
    public float SprintPercent => _sprintDuration > 0f ? _sprintTimeLeft / _sprintDuration : 0f;

    private Rigidbody _rb;
    private PlayerManager _input;
    private PlayerAction _playerAction;

    private Vector3 _moveDirection;
    private bool IsSitting => _playerAction != null && _playerAction.PlayerSitting;
    private bool HasMoveInput => _moveDirection.sqrMagnitude > 0.001f;

    // Ground state
    private bool _isGrounded;          // standing on a walkable surface
    private bool _isSliding;           // standing on a slope too steep to walk
    private Vector3 _groundNormal = Vector3.up;
    private float _lastAirVelocityY;   // remembered so OnLanded knows how hard we hit

    // Sprint
    private bool _isSprinting;
    private float _sprintTimeLeft;

    // Jump (timestamps make coyote time and buffering simple)
    private float _lastGroundedTime = float.NegativeInfinity;
    private float _lastJumpPressedTime = float.NegativeInfinity;
    private float _lastJumpTime = float.NegativeInfinity;
    private bool _jumpHeld;

    // Dash
    private bool _isDashing;
    private bool _canDash = true;
    private bool _hasAirDash = true;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _input = GetComponent<PlayerManager>();
        _playerAction = GetComponent<PlayerAction>();

        _sprintTimeLeft = _sprintDuration;
    }

    private void OnEnable()
    {
        _input.OnJumpPressed += HandleJumpPressed;
        _input.OnJumpReleased += HandleJumpReleased;
        _input.OnDashPressed += HandleDashPressed;
    }

    private void OnDisable()
    {
        _input.OnJumpPressed -= HandleJumpPressed;
        _input.OnJumpReleased -= HandleJumpReleased;
        _input.OnDashPressed -= HandleDashPressed;

        // Coroutines keep running when only the component is disabled, so stop the dash by hand.
        StopAllCoroutines();
        if (_rb != null) _rb.useGravity = true;
        _isDashing = false;
        _canDash = true;
    }

    private void Update()
    {
        _moveDirection = IsSitting ? Vector3.zero : GetCameraRelativeInput();
    }

    private void FixedUpdate()
    {
        if (_isDashing) return;

        CheckGround();
        UpdateSprint();
        if (!IsSitting) FaceMoveDirection();
        ApplyMovement();
        ApplyJump();
        ApplyExtraGravity();

        if (!_isGrounded && !_isSliding) _lastAirVelocityY = _rb.linearVelocity.y;
    }

    // ---------- Input ----------

    private Vector3 GetCameraRelativeInput()
    {
        Vector2 input = _input.MovementInput;

        Vector3 forward = _cameraTransform.forward;
        Vector3 right = _cameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return forward * input.y + right * input.x;
    }

    // ---------- Ground ----------

    // Casts a small sphere down from the feet. Unlike CheckSphere, this also tells us
    // the angle of the surface, which is what lets us walk slopes or slide down them.
    private void CheckGround()
    {
        bool wasOnSomething = _isGrounded || _isSliding;

        _isGrounded = false;
        _isSliding = false;
        _groundNormal = Vector3.up;

        if (Time.time - _lastJumpTime < GroundIgnoreAfterJump) return;

        Vector3 origin = _playerGroundPosition.position + Vector3.up * (_groundCheckRadius + GroundCheckSkin);
        bool hitSomething = Physics.SphereCast(origin, _groundCheckRadius, Vector3.down, out RaycastHit hit,
            GroundCheckSkin + _groundDistance, _groundLayer, QueryTriggerInteraction.Ignore);

        if (!hitSomething) return;

        // A sphere touching the edge of a ledge reports a rounded, tilted normal.
        // A short ray straight down gives the real angle of the surface, so ledge edges don't count as slopes.
        Vector3 normal = hit.normal;
        if (Physics.Raycast(hit.point + Vector3.up * 0.05f, Vector3.down, out RaycastHit ray,
                0.1f, _groundLayer, QueryTriggerInteraction.Ignore))
        {
            normal = ray.normal;
        }

        float angle = Vector3.Angle(normal, Vector3.up);
        _groundNormal = normal;

        if (angle <= _maxWalkAngle) _isGrounded = true;
        else if (angle < 89f) _isSliding = true; // anything near vertical is a wall, not ground

        if (_isGrounded)
        {
            _lastGroundedTime = Time.time;
            _hasAirDash = true;
        }

        if (!wasOnSomething && (_isGrounded || _isSliding))
        {
            OnLanded?.Invoke(-_lastAirVelocityY);
        }
    }

    // ---------- Sprint ----------

    private void UpdateSprint()
    {
        bool wantsSprint = _input.IsSprintHeld && HasMoveInput && _sprintTimeLeft > 0f;
        _isSprinting = wantsSprint && (_isGrounded || _isSprinting);

        if (_isSprinting)
        {
            _sprintTimeLeft = Mathf.Max(_sprintTimeLeft - Time.fixedDeltaTime, 0f);
        }
        else if (!_input.IsSprintHeld)
        {
            _sprintTimeLeft = Mathf.Min(_sprintTimeLeft + _sprintRecharge * Time.fixedDeltaTime, _sprintDuration);
        }
    }

    // ---------- Movement ----------

    private void FaceMoveDirection()
    {
        // While sliding, face the way we're sliding instead of the way the stick points.
        Vector3 faceDirection = _isSliding
            ? Vector3.ProjectOnPlane(_rb.linearVelocity, Vector3.up)
            : _moveDirection;

        if (faceDirection.sqrMagnitude < 0.01f) return;

        Quaternion target = Quaternion.LookRotation(faceDirection);
        _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, target, _turnSpeed * Time.fixedDeltaTime));
    }

    private void ApplyMovement()
    {
        if (_isSliding)
        {
            ApplySlide();
            return;
        }

        float dt = Time.fixedDeltaTime;
        float targetSpeed = _isSprinting ? _sprintSpeed : _speed;
        Vector3 targetVelocity = _moveDirection * targetSpeed;
        Vector3 velocity = _rb.linearVelocity;

        if (_isGrounded)
        {
            // Tilt the movement to follow the slope, so the cat runs smoothly up and down
            // hills instead of launching off downhill or slowing down uphill.
            targetVelocity = Vector3.ProjectOnPlane(targetVelocity, _groundNormal).normalized * targetVelocity.magnitude;

            float rate = HasMoveInput ? _acceleration : _deceleration;
            velocity = Vector3.MoveTowards(velocity, targetVelocity, rate * dt);

            // Cancel the part of gravity that pulls down the slope, so the cat can stand
            // still on a walkable slope without creeping downhill.
            _rb.AddForce(-Vector3.ProjectOnPlane(Physics.gravity, _groundNormal), ForceMode.Acceleration);
        }
        else
        {
            // In the air only steer horizontally, and with less grip than on the ground.
            Vector3 flatVelocity = new Vector3(velocity.x, 0f, velocity.z);
            float rate = HasMoveInput
                ? _acceleration * _airAccelerationMultiplier
                : _deceleration * _airDecelerationMultiplier;

            flatVelocity = Vector3.MoveTowards(flatVelocity, targetVelocity, rate * dt);
            velocity = new Vector3(flatVelocity.x, velocity.y, flatVelocity.z);
        }

        _rb.linearVelocity = velocity;
    }

    // On slopes too steep to walk: speed up downhill, allow some sideways steering,
    // but never let the player walk up the slope.
    private void ApplySlide()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 velocity = _rb.linearVelocity;

        Vector3 downSlope = Vector3.ProjectOnPlane(Vector3.down, _groundNormal).normalized;
        Vector3 acrossSlope = Vector3.Cross(_groundNormal, downSlope).normalized;

        velocity += downSlope * _slideAcceleration * dt;

        // Only the sideways part of the input is used, so pushing uphill does nothing.
        float steer = Vector3.Dot(_moveDirection, acrossSlope);
        velocity += acrossSlope * steer * _slideSteerAcceleration * dt;

        // Limit sideways speed so steering can't build up endless speed.
        float side = Vector3.Dot(velocity, acrossSlope);
        velocity += acrossSlope * (Mathf.Clamp(side, -_speed, _speed) - side);

        // Limit how fast the cat slides down.
        float down = Vector3.Dot(velocity, downSlope);
        if (down > _maxSlideSpeed) velocity -= downSlope * (down - _maxSlideSpeed);

        _rb.linearVelocity = velocity;
    }

    // ---------- Jump ----------

    // We only remember WHEN jump was pressed. ApplyJump decides if that press still counts.
    private void HandleJumpPressed()
    {
        if (IsSitting) return;

        _jumpHeld = true;
        _lastJumpPressedTime = Time.time;
    }

    private void HandleJumpReleased() => _jumpHeld = false;

    private void ApplyJump()
    {
        // Jump buffer: was jump pressed recently enough?
        bool jumpBuffered = Time.time - _lastJumpPressedTime <= _jumpBufferTime;
        if (!jumpBuffered) return;

        // Coyote time: were we on the ground recently enough? (Sliding cats can jump too.)
        bool withinCoyoteTime = Time.time - _lastGroundedTime <= _coyoteTime;
        if (!withinCoyoteTime && !_isSliding) return;

        Vector3 velocity = _rb.linearVelocity;

        if (_isSliding)
        {
            // Jumping off a steep slope pushes the cat away from it.
            Vector3 away = new Vector3(_groundNormal.x, 0f, _groundNormal.z).normalized;
            velocity += away * _slideJumpPush;
        }

        velocity.y = _jumpSpeed;
        _rb.linearVelocity = velocity;

        // Use up the press and the grounded time so one press = one jump.
        _lastJumpPressedTime = float.NegativeInfinity;
        _lastGroundedTime = float.NegativeInfinity;
        _lastJumpTime = Time.time;
        _isGrounded = false;
        _isSliding = false;

        OnJumped?.Invoke();
    }

    // Unity's normal gravity is always on. This adds extra gravity on top of it
    // so jumps feel snappy instead of floaty.
    private void ApplyExtraGravity()
    {
        if (_isGrounded || _isSliding) return;

        Vector3 velocity = _rb.linearVelocity;

        float multiplier;
        if (_jumpHeld && Mathf.Abs(velocity.y) < _apexThreshold) multiplier = _apexGravity; // hang at the peak
        else if (velocity.y < 0f) multiplier = _fallingGravity;
        else if (!_jumpHeld) multiplier = _earlyJumpGravity;                                 // short hop
        else multiplier = _baseGravity;

        velocity.y += Physics.gravity.y * (multiplier - 1f) * Time.fixedDeltaTime;

        if (_fallSpeedCap > 0f) velocity.y = Mathf.Max(velocity.y, -_fallSpeedCap);

        _rb.linearVelocity = velocity;
    }

    // ---------- Dash ----------

    private void HandleDashPressed()
    {
        if (IsSitting || !_canDash || _isDashing) return;

        // One dash in the air, refilled when you land.
        if (!_isGrounded)
        {
            if (!_hasAirDash) return;
            _hasAirDash = false;
        }

        StartCoroutine(DashRoutine());
    }

    private IEnumerator DashRoutine()
    {
        _canDash = false;
        _isDashing = true;
        _rb.useGravity = false;

        Vector3 direction = HasMoveInput ? _moveDirection.normalized : transform.forward;
        _rb.linearVelocity = direction * _dashSpeed;
        yield return new WaitForSeconds(_dashLength);

        _rb.useGravity = true;
        _isDashing = false;
        yield return new WaitForSeconds(_dashCooldown);
        _canDash = true;
    }

    // ---------- Debug ----------

    private void OnDrawGizmosSelected()
    {
        if (_playerGroundPosition == null) return;

        Gizmos.color = _isGrounded ? Color.green : _isSliding ? Color.yellow : Color.red;
        Vector3 origin = _playerGroundPosition.position + Vector3.up * (_groundCheckRadius + GroundCheckSkin);
        Gizmos.DrawWireSphere(origin, _groundCheckRadius);
        Gizmos.DrawWireSphere(origin + Vector3.down * (GroundCheckSkin + _groundDistance), _groundCheckRadius);
    }
}
