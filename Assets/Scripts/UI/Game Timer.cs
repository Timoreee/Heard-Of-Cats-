using System;
using UnityEngine;

public class GameTimer : MonoBehaviour
{
    public static GameTimer Instance {get; private set;}

    [SerializeField] private float _startTime = 120f;

    public float TimeRemaining {get; private set;}
    public bool IsRunning {get; private set;}

    public event Action OnTimerFinished;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

    }

    private void Start()
    {
        TimeRemaining = _startTime;
        IsRunning = true;
    }

    private void Update()
    {
        if (!IsRunning) return;

        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining > 0f) return;

        TimeRemaining = 0f;
        IsRunning = false;
        OnTimerFinished?.Invoke();
    }

}
