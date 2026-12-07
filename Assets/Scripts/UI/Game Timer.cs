using System;
using UnityEngine;

public class GameTimer : MonoBehaviour
{
    public static GameTimer Instance {get; private set;}

    public float TimeElapsed {get; private set;}
    public bool IsRunning {get; private set;}

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        StartTimer();
    }

    private void Update()
    {
        if (!IsRunning) return;
        TimeElapsed += Time.deltaTime;
    }

    // Starts counting again from 0.
    public void StartTimer()
    {
        TimeElapsed = 0f;
        IsRunning = true;
    }

    public void StopTimer() => IsRunning = false;

    public void ResumeTimer() => IsRunning = true;

}
