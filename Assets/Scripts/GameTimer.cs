using UnityEngine;

// A countdown timer you can reuse in any level.
//
//   GameTimer timer = gameObject.AddComponent<GameTimer>();
//   timer.OnTimeUp += LoseTheLevel;      // what happens at 00:00
//   timer.StartTimer(180);               // 3 minutes
//
// It only counts down while it is running, so pause it during
// briefings and end screens. Show it on screen with timer.Display ("02:45").
public class GameTimer : MonoBehaviour
{
    [Tooltip("When this many seconds are left, the timer is 'running low' (turns red, starts beeping).")]
    public float warningSeconds = 30f;

    public float TimeLeft { get; private set; }
    public float StartingTime { get; private set; }
    public bool IsRunning { get; private set; }

    // Fires once, when the timer reaches zero.
    public event System.Action OnTimeUp;

    // Fires every time a whole second passes. Gives the seconds left (e.g. 29, 28, 27...).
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

    // Give the player some time back (never more than the timer started with).
    public void AddTime(float seconds)
    {
        if (finished) return;
        TimeLeft = Mathf.Min(TimeLeft + seconds, StartingTime);
    }

    // Take time away, e.g. as a penalty for a wrong answer.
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

    // 0 when the timer starts, 1 when the time is up. Handy for progress bars.
    public float FractionUsed
    {
        get
        {
            if (StartingTime <= 0) return 0;
            return Mathf.Clamp01(1f - TimeLeft / StartingTime);
        }
    }

    // The time left as text, like "02:45".
    public string Display
    {
        get { return Format(TimeLeft); }
    }

    // Any number of seconds as "mm:ss" (165 -> "02:45").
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
