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

    [Header("Nuorodos")]
    public Ball ball;
    public ScoreManager score;
    public HUDController hud;
    public BallSprint ballSprint;
    public HalfTimePanel halfTimePanel;
    [Range(0f, 1f)] public float aiHalfTimeSubBelow = 0.6f;

    [Header("Uzrasai (Inspector'iuje galima rasyti su lietuviskomis raidemis)")]
    public string periodStartText = "{0} kelinys";
    public string goalText = "IVARTIS!";
    public string halfTimeText = "Kelinio pertrauka";
    public string matchOverText = "Rungtynes baigtos";

    public int CurrentPeriod { get; private set; } = 1;
    public float TimeLeft { get; private set; }
    public MatchState State { get; private set; } = MatchState.Starting;
    public bool ClockRunning => State == MatchState.Playing;

    void Awake()
    {
        Instance = this;
        if (useSettingsPeriod) periodLength = GameSettings.PeriodMinutes * 60f;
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

        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndPeriod();
        }
    }

    IEnumerator StartPeriod()
    {
        State = MatchState.Starting;
        TimeLeft = periodLength;
        if (hud != null) hud.ShowMessage(string.Format(periodStartText, CurrentPeriod), startDelay);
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
        else
        {
            GameSounds.PlayFinalWhistle();
            FinishMatch();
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

    void FinishMatch()
    {
        State = MatchState.Finished;
        string result = matchOverText;
        if (score != null) result += "\n" + score.ScoreLine();
        if (hud != null) hud.ShowMessage(result, 0f);
        Time.timeScale = 0f;                 
    }
    public void ForfeitMatch(string reason)
    {
        if (State == MatchState.Finished) return;
        StopAllCoroutines();
        GameSounds.PlayFinalWhistle();
        State = MatchState.Finished;
        string result = reason;
        if (score != null) result += "\n" + score.ScoreLine();
        if (hud != null) hud.ShowMessage(result, 0f);
        Time.timeScale = 0f;
    }
    void OnGoalScored(Goal goal)
    {
        if (State != MatchState.Playing) return;  

        if (score != null) score.AddGoal(goal);     
        if (hud != null) hud.ShowMessage(goalText, ball != null ? ball.timeInNet : 2f);
    }
}