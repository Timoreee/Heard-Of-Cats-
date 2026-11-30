using UnityEngine;

public class Collectible : MonoBehaviour
{
    [Header("Collectible Settings")]
    [SerializeField] private int _collectibleValue = 1;
    [SerializeField] private float _spinSpeed = 90f;
    [SerializeField] private AudioClip _collectSound;

    private bool _collected;

    private void Update()
    {
        transform.Rotate(0f, _spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (other.GetComponentInParent<PlayerAction>() == null) return;

        _collected = true;

        if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(_collectibleValue);
        if (_collectSound != null) AudioSource.PlayClipAtPoint(_collectSound, transform.position);

        Destroy(gameObject);
    }
}
