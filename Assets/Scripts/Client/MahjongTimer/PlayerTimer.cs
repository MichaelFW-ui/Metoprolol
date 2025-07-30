public class PlayerTimer
{
    private float fixedTime;
    public float Remaining { get; private set; }
    public float LongTimeLeft { get; private set; }
    public bool UsingLong { get; private set; }
    public bool IsRunning { get; private set; }
    private float lastTimestamp;

    public void Configure(float x, float y)
    {
        fixedTime = x;
        LongTimeLeft = y;
    }

    public void ResetLongTime(float y)
    {
        LongTimeLeft = y;
        Remaining = 0;
        UsingLong = false;
        IsRunning = false;
    }

    public void Start(float fixedTime)
    {
        this.fixedTime = fixedTime;
        Remaining = fixedTime;
        UsingLong = false;
        IsRunning = true;
        lastTimestamp = UnityEngine.Time.time;
    }

    public void Stop() => IsRunning = false;

    public void Tick(float currentTime)
    {
        if (!IsRunning) return;
        
        float deltaTime = currentTime - lastTimestamp;
        lastTimestamp = currentTime;
        
        Remaining -= deltaTime;

        if (Remaining <= 0)
        {
            if (!UsingLong && LongTimeLeft > 0)
            {
                UsingLong = true;
                Remaining = LongTimeLeft;
                LongTimeLeft = 0;
            }
            else
            {
                Remaining = 0;
                IsRunning = false;
            }
        }
    }

    public bool IsTimeout() => !IsRunning && Remaining <= 0;
}
