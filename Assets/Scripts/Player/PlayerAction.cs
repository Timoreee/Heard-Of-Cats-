using System.Collections.Generic;
using UnityEngine.Serialization;
using UnityEngine;

public class PlayerAction : MonoBehaviour
{
    private static readonly int AttackTrigger = Animator.StringToHash("Attack");
    private static readonly int SittingBool = Animator.StringToHash("PlayerSitting");
    private readonly HashSet<Rigidbody> _hitThisSwing = new();

    [Header("References")]
    [SerializeField] private PlayerManager _inputManager;
    [SerializeField] private PlayerMovement _movement;
    [SerializeField] private Animator _animator;

    [Header("Pick Up and Drop")]
    [Tooltip("Where dropped powerups appear. Put it a little in front of the cat.")]
    [SerializeField, FormerlySerializedAs("_interactPoint")] private Transform _dropPoint;
    [SerializeField] private float _interactRadius = 1.5f;
    [SerializeField] private float _throwForce = 5f;
    [SerializeField] private LayerMask _interactableLayer;

    [Header("Attack")]
    [SerializeField] private Transform _attackPoint;
    [SerializeField] private float _attackRadius = 1f;
    [SerializeField] private float _attackCooldown = 0.5f;
    [SerializeField] private float _knockbackForce = 5f;
    [Tooltip("How much the knockback pushes upward as well as away.")]
    [SerializeField] private float _knockbackLift = 0.25f;
    [SerializeField] private LayerMask _attackHitLayer;

    private float _nextAttackTime;
    private readonly Collider[] _hitBuffer = new Collider[10];

    public bool PlayerSitting {get; private set;}
    private void Awake()
    {
        if (_inputManager == null) _inputManager = GetComponent<PlayerManager>();
        if (_movement == null) _movement = GetComponent<PlayerMovement>();
    }

    private void OnEnable()
    {
        _inputManager.OnInteractPressed += Interact;
        _inputManager.OnAttackPressed += Attack;
        _inputManager.OnSitPressed += ToggleSit;
        _inputManager.OnInventoryNextPressed += SelectNextPowerup;
        _inputManager.OnInventoryPreviousPressed += SelectPreviousPowerup;
        _inputManager.OnDropPressed += DropSelectedPowerup;
    }

    private void OnDisable()
    {
        _inputManager.OnInteractPressed -= Interact;
        _inputManager.OnAttackPressed -= Attack;
        _inputManager.OnSitPressed -= ToggleSit;
        _inputManager.OnInventoryNextPressed -= SelectNextPowerup;
        _inputManager.OnInventoryPreviousPressed -= SelectPreviousPowerup;
        _inputManager.OnDropPressed -= DropSelectedPowerup;
    }

    // ---------- Picking up ----------

    // Puts the closest powerup into the inventory and removes it from the world.
    private void Interact()
    {
        PowerupManager inventory = PowerupManager.Instance;
        if (inventory == null) return;

        PlayerPickup pickup = FindClosestPickup();
        if (pickup == null) return;

        if (pickup.Data == null)
        {
            Debug.LogWarning($"{pickup.name} has no PowerupData assigned.", pickup);
            return;
        }

        if (inventory.AddPowerup(pickup.Data))
        {
            Destroy(pickup.gameObject);
        }
    }

    private PlayerPickup FindClosestPickup()
    {
        int hitCount = Physics.OverlapSphereNonAlloc(transform.position, _interactRadius, _hitBuffer, _interactableLayer);

        PlayerPickup closest = null;
        float closestDistance = Mathf.Infinity;

        for (int i = 0; i < hitCount; i++)
        {
            PlayerPickup pickup = _hitBuffer[i].GetComponentInParent<PlayerPickup>();
            if (pickup == null) continue;

            float distance = (pickup.transform.position - transform.position).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = pickup;
            }
        }

        return closest;
    }

    // ---------- Inventory ----------

    private void SelectNextPowerup()
    {
        if (PowerupManager.Instance != null) PowerupManager.Instance.SelectNext();
    }

    private void SelectPreviousPowerup()
    {
        if (PowerupManager.Instance != null) PowerupManager.Instance.SelectPrevious();
    }

    // Takes the selected powerup out of the inventory and puts a fresh copy back into the world.
    private void DropSelectedPowerup()
    {
        PowerupManager inventory = PowerupManager.Instance;
        if (inventory == null) return;

        PowerupData selected = inventory.SelectedPowerup;
        if (selected == null) return;

        if (selected.prefab == null)
        {
            Debug.LogWarning($"{selected.powerupName} has no prefab, so it can't be dropped.", selected);
            return;
        }

        inventory.RemoveSelectedPowerup();

        Transform point = _dropPoint != null ? _dropPoint : transform;
        GameObject dropped = Instantiate(selected.prefab, point.position, point.rotation);
        if (dropped.TryGetComponent(out Rigidbody rb))
        {
            rb.linearVelocity = transform.forward * _throwForce;
        }
    }

    // ---------- Attack ----------

    private void Attack()
    {
        if (Time.time < _nextAttackTime) return;
        _nextAttackTime = Time.time + _attackCooldown;

        if (_animator != null) _animator.SetTrigger(AttackTrigger);
        if (_attackPoint == null) return;

        _hitThisSwing.Clear();
        int hitCount = Physics.OverlapSphereNonAlloc(_attackPoint.position, _attackRadius, _hitBuffer, _attackHitLayer);

        for (int i = 0; i < hitCount; i++)
        {
            Rigidbody target = _hitBuffer[i].attachedRigidbody;
            if (target == null || target.isKinematic) continue;
            if (target.transform.IsChildOf(transform)) continue;
            if (!_hitThisSwing.Add(target)) continue;   // already hit this swing (object has several colliders)

            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            direction = direction.normalized + Vector3.up * _knockbackLift;

            target.AddForce(direction.normalized * _knockbackForce, ForceMode.Impulse);
        }
    }

    // ---------- Sitting ----------

    private void ToggleSit()
    {
        // Only sit down while standing on the ground (not mid-air or sliding).
        if (!PlayerSitting && _movement != null && !_movement.IsGrounded) return;

        PlayerSitting = !PlayerSitting;
        if (_animator != null) _animator.SetBool(SittingBool, PlayerSitting);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, _interactRadius);

        if (_attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(_attackPoint.position, _attackRadius);
        }
    }
}
