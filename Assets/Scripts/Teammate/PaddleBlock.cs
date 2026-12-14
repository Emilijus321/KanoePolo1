using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BallHandler))]
public class PaddleBlock : MonoBehaviour
{
    [Header("Blokas")]
    public float reach = 1.8f;
    public float minHeight = 0.3f;
    public float maxHeight = 3.2f;
    public float activeTime = 0.4f;
    public float missPenalty = 0.6f;
    public float dropSpeed = 2f;

    [Header("Atmusimas prie saves")]
    [Range(0f, 1f)] public float keepChance = 0.6f;
    public float keepDistance = 1.2f;
    public float keepTravelTime = 0.8f;

    [Header("Tikimybes")]
    public float chanceMultiplier = 1f;
    [Range(0f, 1f)] public float fastPassChance = 0.4f;
    [Range(0f, 1f)] public float lobPassChance = 0.05f;
    [Range(0f, 1f)] public float dribbleChance = 0.75f;
    [Range(0f, 1f)] public float freeThrowChance = 0.5f;
    [Range(0f, 1f)] public float perfectShotChance = 0.1f;
    [Range(0f, 1f)] public float goodShotChance = 0.2f;
    [Range(0f, 1f)] public float okShotChance = 0.35f;
    [Range(0f, 1f)] public float poorShotChance = 0.5f;

    [Header("AI")]
    [Range(0f, 1f)] public float aiTryChance = 0.8f;
    public float aiLookAhead = 0.35f;

    [Header("Fake metimas")]
    [Range(0f, 1f)] public float fakeBiteChance = 0.4f;
    public float fakeReactRange = 3f;

    public bool IsBlocking => Time.time < activeUntil;
    public bool Locked => Time.time < lockedUntil;

    BallHandler handler;
    Goalkeeper keeper;
    Animator animator;
    Ball ball;
    Rigidbody2D ballRb;
    BallSprint sprint;
    bool animBlockLeftParam;
    bool animBlockRightParam;
    float activeUntil = -1f;
    float lockedUntil = -1f;
    int rolledThrow = -1;
    int aiDecidedThrow = -1;

    void OnEnable() { BallHandler.Faked += OnFaked; }
    void OnDisable() { BallHandler.Faked -= OnFaked; }

    void OnFaked(BallHandler thrower)
    {
        if (handler == null || handler.playerControlled || thrower.team == handler.team) return;
        if (!CanBlock()) return;
        if (Vector2.Distance(thrower.transform.position, transform.position) > fakeReactRange) return;
        if (Random.value <= fakeBiteChance) StartBlock();
    }

    void Awake()
    {
        handler = GetComponent<BallHandler>();
        keeper = GetComponent<Goalkeeper>();
        animator = GetComponent<Animator>();
        if (animator != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "BlockLeft") animBlockLeftParam = true;
                if (p.name == "BlockRight") animBlockRightParam = true;
            }
    }

    void Start()
    {
        ball = FindFirstObjectByType<Ball>();
        if (ball != null) ballRb = ball.GetComponent<Rigidbody2D>();
        sprint = FindFirstObjectByType<BallSprint>();
    }

    void Update()
    {
        if (!CanBlock()) return;

        if (handler.playerControlled)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) StartBlock();
        }
        else if (BallComing()) StartBlock();
    }

    void FixedUpdate()
    {
        if (!IsBlocking || ball == null) return;
        if (!IsOpponentThrow() || ball.ThrowId == rolledThrow) return;
        if (ball.Height < minHeight || ball.Height > maxHeight) return;
        if (Vector2.Distance(ball.transform.position, transform.position) > reach) return;

        rolledThrow = ball.ThrowId;
        if (Random.value > BlockChance()) return;

        Vector2 ballPos = ball.transform.position;
        Vector2 velocity;
        if (Random.value <= keepChance)
        {
            Vector2 spot = (Vector2)transform.position - (Vector2)transform.up * keepDistance;
            velocity = (spot - ballPos) / Mathf.Max(0.1f, keepTravelTime);
        }
        else velocity = Random.insideUnitCircle.normalized * dropSpeed;

        ball.Deflect(ballPos, velocity, 0.5f, handler);
        lockedUntil = activeUntil;
    }

    // ---------- Pagalbiniai ----------
    bool CanBlock()
    {
        if (ball == null || PauseMenu.IsPaused || Locked) return false;
        if (GameManager.Instance != null && GameManager.Instance.State != MatchState.Playing) return false;
        if (sprint != null && sprint.Running) return false;
        if (handler.HasBall || handler.IsCapsized) return false;
        if (keeper != null && keeper.IsGoalkeeping) return false;
        return true;
    }

    bool IsOpponentThrow()
    {
        return ball.Owner == null && ball.Kind != ThrowKind.None && ball.LastTouchTeam != handler.team;
    }

    bool BallComing()
    {
        if (!IsOpponentThrow() || ball.ThrowId == aiDecidedThrow) return false;

        Vector2 ballPos = ball.transform.position;
        Vector2 v = ballRb.linearVelocity;
        if (v.sqrMagnitude < 0.01f) return false;

        Vector2 rel = (Vector2)transform.position - ballPos;
        float t = Vector2.Dot(rel, v) / v.sqrMagnitude;
        if (t < 0f || t > aiLookAhead) return false;
        if (Vector2.Distance(ballPos + v * t, transform.position) > reach) return false;

        aiDecidedThrow = ball.ThrowId;
        return Random.value <= aiTryChance;
    }

    void StartBlock()
    {
        activeUntil = Time.time + activeTime;
        lockedUntil = activeUntil + missPenalty;

        Vector2 toBall = (Vector2)ball.transform.position - (Vector2)transform.position;
        bool left = Vector2.Dot(toBall, -transform.right) >= 0f;

        if (left && animBlockLeftParam) animator.SetTrigger("BlockLeft");
        else if (!left && animBlockRightParam) animator.SetTrigger("BlockRight");
    }

    float BlockChance()
    {
        return Mathf.Clamp01(BaseBlockChance() * chanceMultiplier);
    }

    float BaseBlockChance()
    {
        switch (ball.Kind)
        {
            case ThrowKind.FastPass: return fastPassChance;
            case ThrowKind.LobPass: return lobPassChance;
            case ThrowKind.Dribble: return dribbleChance;
            case ThrowKind.Shot:
                switch (ball.ShotQuality)
                {
                    case ShotQuality.Perfect: return perfectShotChance;
                    case ShotQuality.Good: return goodShotChance;
                    case ShotQuality.Ok: return okShotChance;
                    default: return poorShotChance;
                }
            default: return freeThrowChance;
        }
    }
}