using UnityEngine;

public class TutorialBox : MonoBehaviour
{
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _levelCompleteSound;
    
    private void Awake()
    {
        if (_audioSource == null) _audioSource = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null) return;

        Debug.Log("You Win", this);

        if (_audioSource != null) _audioSource.PlayOneShot(_levelCompleteSound);
    }
}
