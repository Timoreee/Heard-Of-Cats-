using UnityEngine;
using UnityEngine.Serialization;

public class Cam : MonoBehaviour
{
    private const float LookSpeedMultiplier = 5f;

    [Header("References")]
    [SerializeField, FormerlySerializedAs("player")] private Transform _player;
    [SerializeField] private PlayerInputManager _inputManager;

    [Header("Position")]
    [SerializeField] private float _cameraHeight = 1.5f;
    [SerializeField] private float _cameraDistance = 5f;

    [Header("Look")]
    [SerializeField] private float _xSensitivity = 1f;
    [SerializeField] private float _ySensitivity = 1f;
    [SerializeField] private float _minimumAngle = -30f;
    [SerializeField] private float _maximumAngle = 70f;
    [SerializeField] private float _smoothingTime = 0.05f;

    [Header("Collision")]
    [SerializeField] private LayerMask _collisionLayer;
    [SerializeField] private float _collisionRadius = 0.2f;
    [SerializeField] private float _minimumPlayerDistance = 1f;


    private float _yaw;
    private float _pitch;
    private Vector3 _currentRotation;
    private Vector3 _rotationVelocity;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }


    private void LateUpdate()
    {
       if (_player == null || _inputManager == null) return;

        UpdateRotation();

        Quaternion rotation = Quaternion.Euler(_currentRotation.x, _currentRotation.y, 0f);
        Vector3 focusPoint = _player.position + Vector3.up * _cameraHeight;
        Vector3 backwards = rotation * Vector3.back;

        float distance = GetUnblockedDistance(focusPoint, backwards);

        transform.position = focusPoint + backwards * distance;
        transform.LookAt(focusPoint);
    }

    private void UpdateRotation()
    {
        Vector2 look = _inputManager.LookInput;

        _yaw += look.x * _xSensitivity * LookSpeedMultiplier;
        _pitch -= look.y * _ySensitivity * LookSpeedMultiplier;
        _pitch = Mathf.Clamp(_pitch, _minimumAngle, _maximumAngle);

        Vector3 targetRotation = new Vector3(_pitch, _yaw, 0f);
        _currentRotation = Vector3.SmoothDamp(_currentRotation, targetRotation, ref _rotationVelocity, _smoothingTime);
    }

    private float GetUnblockedDistance(Vector3 focusPoint, Vector3 direction)
    {
        bool blocked = Physics.SphereCast(focusPoint, _collisionRadius, direction, out RaycastHit hit,
            _cameraDistance, _collisionLayer, QueryTriggerInteraction.Ignore);

        if (!blocked) return _cameraDistance;
        return Mathf.Clamp(hit.distance, _minimumPlayerDistance, _cameraDistance);
    }
}
