using UnityEngine;

[RequireComponent(typeof(AudioSource), typeof(PlayerInputManager))]
public class PlayerVoice : MonoBehaviour
{
    [Header("Meow")]
    [SerializeField] private AudioClip[] _meowSFX;
    [SerializeField] private float _minMeowPitch = 0.9f;
    [SerializeField] private float _maxMeowPitch = 1f;
    [SerializeField] private float _meowCooldown = 0.5f;

    [Header("Hiss")]
    [SerializeField] private AudioClip[] _hissSFX;
    [SerializeField] private float _minHissPitch = 0.9f;
    [SerializeField] private float _maxHissPitch = 1f;
    [SerializeField] private float _hissCooldown = 0.5f;

    private AudioSource _audioSource;
    private PlayerInputManager _input;
    private float _nextMeowTime;
    private float _nextHissTime;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _input = GetComponent<PlayerInputManager>();
    }

    private void OnEnable()
    {
        _input.OnMeowPressed += Meow;
        _input.OnHissPressed += Hiss;
    }

    private void OnDisable()
    {
        _input.OnMeowPressed -= Meow;
        _input.OnHissPressed -= Hiss;
    }

    private void Meow()
    {
        if (Time.time < _nextMeowTime) return;
        _nextMeowTime = Time.time + _meowCooldown;
        PlayRandomClip(_meowSFX, _minMeowPitch, _maxMeowPitch);
    }

    private void Hiss()
    {
        if (Time.time < _nextHissTime) return;
        _nextHissTime = Time.time + _hissCooldown;
        PlayRandomClip(_hissSFX, _minHissPitch, _maxHissPitch);
    }

    // Plays one clip from the list at a slightly random pitch, so repeats don't sound identical.
    private void PlayRandomClip(AudioClip[] clips, float minPitch, float maxPitch)
    {
        if (clips == null || clips.Length == 0) return;

        _audioSource.pitch = Random.Range(minPitch, maxPitch);
        _audioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
    }
}
