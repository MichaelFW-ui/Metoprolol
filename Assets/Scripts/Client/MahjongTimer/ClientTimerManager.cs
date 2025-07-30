using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ClientTimerManager  : MonoBehaviour
{
    private readonly PlayerTimer playerTimer;

    private readonly float fixedTime;
    private readonly float longTime;

    TimerUIManager timerUIManager;

    public ClientTimerManager(float xTime, float yTime)
    {
        this.fixedTime = xTime;
        this.longTime = yTime;
        playerTimer = new PlayerTimer();
        playerTimer.Configure(xTime, yTime);
    }

    public void ResetLongTime()
    {
        playerTimer.ResetLongTime(longTime);
    }

    public void StartTimer()
    {
        playerTimer.Start(fixedTime);
    }

    public void Update()
    {
        Tick(UnityEngine.Time.time);
        timerUIManager.UpdateUI((int)playerTimer.Remaining, (int)playerTimer.LongTimeLeft);
    }

    public void StopTimer()
    {
        playerTimer.Stop();
    }

    public bool IsTimeout()
    {
        return playerTimer.IsTimeout();
    }

    public void Tick(float currentTime)
    {
        playerTimer.Tick(currentTime);
    }
}
