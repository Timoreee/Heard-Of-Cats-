using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody), typeof(PlayerInputManager))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _playerGroundPosition;
    [SerializeField] private Transform _cameraTransform;

    [Header("Move")]
    [SerializeField] private float _speed = 10f;
    [SerializeField] private float _acceleration = 60f;
    [SerializeField] private float _deceleration = 80f;
    [SerializeField] private float _turnSpeed = 720f;

    [Header("Sprinting")]
    [SerializeField] private float _sprintSpeed = 15f;
    [SerializeField] private float _sprintDuration = 10f;
    [SerializeField] private float _sprintRecharge = 1f;

    
    [Header("Ground Check")]
    [SerializeField] private float _groundDistance = 0.2f;
    [SerializeField] private LayerMask _groundLayer;

    // Gravity values are multipliers: 1 = normal gravity, 2 = twice as strong.
    [Header("Jump")]
    [SerializeField] private float _jumpSpeed = 8f;
    [Tooltip("Gravity while rising holding jump")]
    [SerializeField] private float _baseGravity = 1f;
    [Tooltip("Gravity after letting go of jumps (for short hops)")]
    [SerializeField] private float _earlyJumpGravity = 2f;
    [Tooltip("Gravity while falling")]
    [SerializeField] private float _fallingGravity = 2.5f;
    [Tooltip("Fastest the player can fall (0 = no limit)")]
    [SerializeField] private float _fallSpeedCap = 20f;

    [Header("Dash")]
    [SerializeField] private float _dashSpeed;
    [SerializeField] private float _dashLength;
    [SerializeField] private float _dashCooldown;


    private Rigidbody _rb;
    private PlayerInputManager _input;
    private PlayerAction _playerAction;

    private Vector3 _moveDirection;
    private bool _isGrounded;
    private bool _isSprinting;
    private float _sprintTimeLeft;
    private bool IsSitting => _playerAction != null && _playerAction.PlayerSitting;
    private bool HasMoveInput => _moveDirection.sqrMagnitude > 0.001f;

    private bool _jumpTriggered;
    private bool _jumpHeld;

    private bool _isDashing;
    private bool _canDash = true;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _input = GetComponent<PlayerInputManager>();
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

        // Disabling the object stops the dash halfway, this resets it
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

        _isGrounded = Physics.CheckSphere(_playerGroundPosition.position, _groundDistance, _groundLayer);

        UpdateSprint();
        if (!IsSitting) FaceMoveDirection();
        ApplyMovement();
        ApplyJump();
        ApplyExtraGravity();
    }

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

    private void FaceMoveDirection()
    {
        if (!HasMoveInput) return;
        Quaternion target = Quaternion.LookRotation(_moveDirection);
        _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, target, _turnSpeed * Time.fixedDeltaTime));
    }


    // Speeds up or slows down smoothly instead of snapping to full speed.
    private void ApplyMovement()
    {
        float targetSpeed = _isSprinting ? _sprintSpeed : _speed;
        Vector3 targetVelocity = _moveDirection * targetSpeed;

        Vector3 velocity = _rb.linearVelocity;
        Vector3 flatVelocity = new Vector3(velocity.x, 0f, velocity.z);

        float rate = HasMoveInput ? _acceleration : _deceleration;
        flatVelocity = Vector3.MoveTowards(flatVelocity, targetVelocity, rate * Time.fixedDeltaTime);

        _rb.linearVelocity = new Vector3(flatVelocity.x, velocity.y, flatVelocity.z);
    }

    private void HandleJumpPressed()
    {
        if (IsSitting) return;

        _jumpHeld = true;
        if (_isGrounded) _jumpTriggered = true;
    }

    private void HandleJumpReleased() => _jumpHeld = false;

    private void ApplyJump()
    {
        if (!_jumpTriggered) return;
        _jumpTriggered = false;

        Vector3 velocity = _rb.linearVelocity;
        velocity.y = _jumpSpeed;
        _rb.linearVelocity = velocity;
    }

    // Unity's normal gravity is always on. This adds extra gravity on top of it
    // so jumps feel snappy instead of floaty.
    private void ApplyExtraGravity()
    {
        Vector3 velocity = _rb.linearVelocity;
        if (_isGrounded && velocity.y <= 0f) return;

        float multiplier = 1f;
        if (velocity.y < 0f) multiplier = _fallingGravity;
        else if (velocity.y > 0f) multiplier = _jumpHeld ? _baseGravity : _earlyJumpGravity;

        velocity.y += Physics.gravity.y * (multiplier - 1f) * Time.fixedDeltaTime;

        if (_fallSpeedCap > 0f) velocity.y = Mathf.Max(velocity.y, -_fallSpeedCap);

        _rb.linearVelocity = velocity;
    }

    private void HandleDashPressed()
    {
        if (IsSitting || !_canDash || _isDashing) return;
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
    
}
