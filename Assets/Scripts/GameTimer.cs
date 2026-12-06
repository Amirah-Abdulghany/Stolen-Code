using UnityEngine;

public class GameTimer : MonoBehaviour
{
    [Tooltip("Seconds left when the timer turns red")]
    public float warningSeconds = 30f;

    public float TimeLeft { get; private set; }
    public float StartingTime { get; private set; }
    public bool IsRunning { get; private set; }

    public event System.Action OnTimeUp;

    public event System.Action<int> OnSecondPassed;

    bool finished;

    public void StartTimer(float seconds)
    {
        StartingTime = seconds;
        TimeLeft = seconds;
        finished = false;
        IsRunning = true;
    }

    public void Pause()
    {
        IsRunning = false;
    }

    public void Resume()
    {
        if (!finished)
            IsRunning = true;
    }

    public void AddTime(float seconds)
    {
        if (finished) return;
        TimeLeft = Mathf.Min(TimeLeft + seconds, StartingTime);
    }

    public void RemoveTime(float seconds)
    {
        if (finished) return;
        TimeLeft -= seconds;
        if (TimeLeft <= 0)
            Finish();
    }

    public bool IsRunningLow
    {
        get { return TimeLeft <= warningSeconds; }
    }

    public float FractionUsed
    {
        get
        {
            if (StartingTime <= 0) return 0;
            return Mathf.Clamp01(1f - TimeLeft / StartingTime);
        }
    }

    public string Display
    {
        get { return Format(TimeLeft); }
    }

    public static string Format(float seconds)
    {
        int whole = Mathf.CeilToInt(Mathf.Max(seconds, 0));
        return (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
    }

    void Update()
    {
        if (!IsRunning) return;

        int secondBefore = Mathf.CeilToInt(TimeLeft);
        TimeLeft -= Time.deltaTime;
        int secondAfter = Mathf.CeilToInt(TimeLeft);

        if (secondAfter < secondBefore && secondAfter > 0 && OnSecondPassed != null)
            OnSecondPassed(secondAfter);

        if (TimeLeft <= 0)
            Finish();
    }

    void Finish()
    {
        TimeLeft = 0;
        IsRunning = false;
        if (finished) return;

        finished = true;
        if (OnTimeUp != null)
            OnTimeUp();
    }
}
