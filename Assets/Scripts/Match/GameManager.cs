using System.Collections;
using UnityEngine;

public enum TeamSide { A, B }
public enum MatchState { Starting, Playing, GoalPause, HalfTime, Finished }
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Rungtynes")]
    public int periods = 2;
    public float periodLength = 600f;        
    public float startDelay = 2f;        
    public float halfTimeBreak = 3f;        

    [Header("Nuorodos")]
    public Ball ball;
    public ScoreManager score;
    public HUDController hud;
    public BallSprint ballSprint;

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
        TimeLeft = periodLength;
    }

    void OnEnable()
    {
        Ball.GoalScored += OnGoalScored;
        Ball.BallReset += OnBallReset;
    }

    void OnDisable()
    {
        Ball.GoalScored -= OnGoalScored;
        Ball.BallReset -= OnBallReset;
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
        if (CurrentPeriod < periods) StartCoroutine(HalfTime());
        else FinishMatch();
    }

    IEnumerator HalfTime()
    {
        State = MatchState.HalfTime;
        if (hud != null) hud.ShowMessage(halfTimeText, halfTimeBreak);
        yield return new WaitForSeconds(halfTimeBreak);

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

    void OnGoalScored(Goal goal)
    {
        if (State != MatchState.Playing) return;  

        if (score != null) score.AddGoal(goal);
        State = MatchState.GoalPause;       
        if (hud != null) hud.ShowMessage(goalText, ball != null ? ball.timeInNet : 2f);
    }

    void OnBallReset()
    {
        if (State == MatchState.GoalPause) State = MatchState.Playing;
    }
}