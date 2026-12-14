using System.Collections;
using UnityEngine;

public enum TeamSide { A, B }
public enum MatchState { Starting, Playing, HalfTime, Finished }
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Rungtynes")]
    public int periods = 2;
    public float periodLength = 600f;
    public bool useSettingsPeriod = true;
    public float startDelay = 2f;
    public float halfTimeBreak = 3f;

    [Header("Pratesimas (auksinis ivartis)")]
    public bool goldenGoal = false;
    [Range(0.1f, 1f)] public float overtimeFactor = 0.5f;
    public float overtimeBreak = 3f;

    [Header("Nuorodos")]
    public Ball ball;
    public ScoreManager score;
    public HUDController hud;
    public BallSprint ballSprint;
    public HalfTimePanel halfTimePanel;
    [Range(0f, 1f)] public float aiHalfTimeSubBelow = 0.6f;

    [Header("Uzrasai")]
    public string periodStartText = "Period {0}";
    public string goalText = "GOAL!";
    public string halfTimeText = "Half-time";
    public string matchOverText = "Full time";
    public string overtimeText = "GOLDEN GOAL OVERTIME";
    public string goldenGoalText = "GOLDEN GOAL!";

    public int CurrentPeriod { get; private set; } = 1;
    public float TimeLeft { get; private set; }
    public MatchState State { get; private set; } = MatchState.Starting;
    public bool ClockRunning => State == MatchState.Playing;
    public bool InOvertime { get; private set; }
    public bool WentToOvertime { get; private set; }
    public TeamSide? ForfeitLoser { get; private set; }

    public event System.Action MatchEnded;

    void Awake()
    {
        Instance = this;
        if (useSettingsPeriod) periodLength = GameSettings.DisplayPeriodMinutes * 60f;
        TimeLeft = periodLength;
    }

    void OnEnable()
    {
        Ball.GoalScored += OnGoalScored;
    }

    void OnDisable()
    {
        Ball.GoalScored -= OnGoalScored;
    }

    void Start()
    {
        StartCoroutine(StartPeriod());
    }

    void Update()
    {
        if (State != MatchState.Playing) return;

        TimeLeft -= Time.deltaTime * GameSettings.ClockSpeed;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndPeriod();
        }
    }

    // ---------- Kelinai ----------
    IEnumerator StartPeriod()
    {
        State = MatchState.Starting;
        TimeLeft = InOvertime ? periodLength * overtimeFactor : periodLength;
        string text = InOvertime ? overtimeText : string.Format(periodStartText, CurrentPeriod);
        if (hud != null) hud.ShowMessage(text, startDelay);
        yield return new WaitForSeconds(startDelay);

        if (ballSprint != null) yield return StartCoroutine(ballSprint.Run());

        State = MatchState.Playing;
    }

    void EndPeriod()
    {
        if (CurrentPeriod < periods)
        {
            GameSounds.PlayWhistle();
            StartCoroutine(HalfTime());
        }
        else if (goldenGoal && score != null && score.ScoreA == score.ScoreB)
        {
            GameSounds.PlayWhistle();
            StartCoroutine(Overtime());
        }
        else
        {
            GameSounds.PlayFinalWhistle();
            FinishMatch(matchOverText);
        }
    }

    IEnumerator HalfTime()
    {
        State = MatchState.HalfTime;

        foreach (Squad s in FindObjectsByType<Squad>())
        {
            s.FinishPending();
            if (s.autoChoose) s.AutoHalfTimeSubs(aiHalfTimeSubBelow);
        }

        if (halfTimePanel != null)
            yield return StartCoroutine(halfTimePanel.Run(halfTimeBreak));
        else
        {
            if (hud != null) hud.ShowMessage(halfTimeText, halfTimeBreak);
            yield return new WaitForSeconds(halfTimeBreak);
        }

        CurrentPeriod++;

        foreach (Goal goal in Goal.All)
            goal.defendingTeam = goal.defendingTeam == TeamSide.A ? TeamSide.B : TeamSide.A;

        if (ball != null) ball.ResetToCenter();

        yield return StartCoroutine(StartPeriod());
    }

    IEnumerator Overtime()
    {
        State = MatchState.HalfTime;
        if (hud != null) hud.ShowMessage(overtimeText, overtimeBreak);
        yield return new WaitForSeconds(overtimeBreak);

        CurrentPeriod++;
        InOvertime = true;
        WentToOvertime = true;
        if (ball != null) ball.ResetToCenter();

        yield return StartCoroutine(StartPeriod());
    }

    // ---------- Pabaiga ----------
    void FinishMatch(string title)
    {
        State = MatchState.Finished;
        string result = title;
        if (score != null) result += "\n" + score.ScoreLine();
        if (hud != null) hud.ShowMessage(result, 0f);
        Time.timeScale = 0f;
        MatchEnded?.Invoke();
    }

    public void ForfeitMatch(string reason, TeamSide? loser = null)
    {
        if (State == MatchState.Finished) return;
        StopAllCoroutines();
        GameSounds.PlayFinalWhistle();
        ForfeitLoser = loser;
        FinishMatch(reason);
    }

    void OnGoalScored(Goal goal)
    {
        if (State != MatchState.Playing) return;

        if (score != null) score.AddGoal(goal);

        if (InOvertime)
        {
            StopAllCoroutines();
            GameSounds.PlayFinalWhistle();
            FinishMatch(goldenGoalText);
            return;
        }

        if (hud != null) hud.ShowMessage(goalText, ball != null ? ball.timeInNet : 2f);
    }
}