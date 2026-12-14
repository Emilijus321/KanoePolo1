using UnityEngine;
public class RulesManager : MonoBehaviour
{
    public float shotClockLength = 60f;
    public bool resetOnFrameHit = true;
    public bool resetOnShot = true;

    public Ball ball;
    public HUDController hud;
    public string shotClockViolationText = "Shot clock violation!";

    public float ShotClock { get; private set; }
    public bool HasPossession { get; private set; }
    public TeamSide PossessionTeam { get; private set; }

    void Awake()
    {
        ShotClock = shotClockLength;
        if (ball == null) ball = FindFirstObjectByType<Ball>();
    }

    void OnEnable()
    {
        Ball.Caught += OnBallCaught;
        Ball.GoalScored += OnGoalScored;
        Ball.FrameHit += OnFrameHit;
        Ball.BallReset += OnBallReset;
        Ball.Thrown += OnThrown;
    }

    void OnDisable()
    {
        Ball.Caught -= OnBallCaught;
        Ball.GoalScored -= OnGoalScored;
        Ball.FrameHit -= OnFrameHit;
        Ball.BallReset -= OnBallReset;
        Ball.Thrown -= OnThrown;
    }

    void Update()
    {
        if (GoalRestart.Active || OutOfBounds.SetPieceActive) return;
        bool clockRunning = GameManager.Instance == null || GameManager.Instance.ClockRunning;
        if (!clockRunning || !HasPossession) return;

        ShotClock -= Time.deltaTime * GameSettings.ClockSpeed;
        if (ShotClock <= 0f) ShotClockViolation();
    }

    // ---------- Ivykiai ----------
    void OnBallCaught(BallHandler handler)
    {
        if (!HasPossession || handler.team != PossessionTeam)
        {
            HasPossession = true;
            PossessionTeam = handler.team;
            ShotClock = shotClockLength;
        }
    }

    void OnThrown(BallHandler thrower)
    {
        if (resetOnShot && ball != null && ball.Kind == ThrowKind.Shot) ShotClock = shotClockLength;
    }

    public void StartPossession(TeamSide t)
    {
        HasPossession = true;
        PossessionTeam = t;
        ShotClock = shotClockLength;
    }

    void OnFrameHit(Goal goal)
    {
        if (resetOnFrameHit) ShotClock = shotClockLength;
    }

    void OnGoalScored(Goal goal) { ClearPossession(); }
    void OnBallReset() { ClearPossession(); }

    void ClearPossession()
    {
        HasPossession = false;
        ShotClock = shotClockLength;
    }

    // ---------- Pazeidimas ----------
    void ShotClockViolation()
    {
        TeamSide other = PossessionTeam == TeamSide.A ? TeamSide.B : TeamSide.A;
        Vector2 spot = ball != null ? (Vector2)ball.transform.position : Vector2.zero;
        ClearPossession();

        if (FoulManager.Instance != null && FoulManager.CanCall)
        {
            FoulManager.Instance.TurnOver(other, spot, shotClockViolationText);
            return;
        }

        if (hud != null) hud.ShowMessage(shotClockViolationText, 2f);
        if (ball != null) ball.ResetToCenter();
    }
}
