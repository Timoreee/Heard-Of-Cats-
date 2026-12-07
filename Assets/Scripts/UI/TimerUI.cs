using TMPro;
using UnityEngine;

public class TimerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _overTimeColor = Color.red;
    [Tooltip("after this many seconds the timer turns red")]
    [SerializeField] private float _overTimeLimit = 120f;

    private void Update()
    {
        GameTimer timer = GameTimer.Instance;
        if (timer == null) return;

        int totalSeconds = Mathf.FloorToInt(timer.TimeElapsed);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        _timerText.text = $"{minutes}:{seconds:00}";
        _timerText.color = timer.TimeElapsed >= _overTimeLimit ? _overTimeColor : _normalColor;
    }
}
