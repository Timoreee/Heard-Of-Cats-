using TMPro;
using UnityEngine;

public class TimerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _lowTimeColor = Color.red;
    [SerializeField] private float _lowTimeWarning = 10f;

    private void Start()
    {
        if (GameTimer.Instance != null) GameTimer.Instance.OnTimerFinished += ShowTimesUp;
    }

    private void OnDestroy()
    {
        if (GameTimer.Instance != null) GameTimer.Instance.OnTimerFinished -= ShowTimesUp;
    }

    private void Update()
    {
        GameTimer timer = GameTimer.Instance;
        if (timer == null || !timer.IsRunning) return;

        int totalSeconds = Mathf.CeilToInt(timer.TimeRemaining);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        _timerText.text = $"{minutes}:{seconds:00}";
        _timerText.color = timer.TimeRemaining <= _lowTimeWarning ? _lowTimeColor : _normalColor;
    }

    private void ShowTimesUp()
    {
        _timerText.text = "Time is Up!";
        _timerText.color = _lowTimeColor;
    }
}
