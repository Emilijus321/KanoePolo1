using System.Collections;
using UnityEngine;

public class OutOfBounds : MonoBehaviour
{
    public static bool Active { get; private set; }
    public static bool CornerActive { get; private set; }
    public static TeamSide CornerTeam { get; private set; }
    public static Vector2 CornerSpot { get; private set; }
    public static Vector2 CornerFace { get; private set; }
    public static float CornerRadius { get; private set; }
    public static bool HelperAllowed { get; private set; }
    public static BallHandler ProtectedTaker { get; private set; }

    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;
    public HUDController hud;
    public RulesManager rules;

    [Header("Aiksteles ribos (jei yra BuoyLine - paims is jo)")]
    public float fieldLength = 35f;
    public float fieldWidth = 23f;

    [Header("Uzribis")]
    public float outMargin = 0.2f;
    public float insideOffset = 0.6f;
    public float restartDelay = 1f;
    public bool heldBallCanGoOut = true;
    public float throwInGrace = 1f;
    public string outText = "UZRIBIS!";

    [Header("Kampinis")]
    public string cornerText = "KAMPINIS!";
    public float cornerRadius = 2f;
    public float cornerRaiseTime = 0.6f;
    public float helpMargin = 1.5f;
    public float takerMoveSpeed = 3f;
    public float takerTurnSpeed = 180f;

    public TeamSide AwardedTeam { get; private set; }

    bool restricting;
    BallHandler throwInTaker;
    float graceUntil = -1f;
    bool helperUsed;

    Rigidbody2D takerRb;
    RigidbodyConstraints2D takerOldConstraints;
    bool takerArrived;

    void Awake()
    {
        Active = false;
        CornerActive = false;
        HelperAllowed = false;
        ProtectedTaker = null;
        CornerRadius = cornerRadius;
        if (ball == null) ball = FindFirstObjectByType<Ball>();
        if (hud == null) hud = FindFirstObjectByType<HUDController>();
        if (rules == null) rules = FindFirstObjectByType<RulesManager>();

        BuoyLine buoys = FindFirstObjectByType<BuoyLine>();
        if (buoys != null)
        {
            fieldLength = buoys.fieldLength;
            fieldWidth = buoys.fieldWidth;
        }
    }

    void OnEnable()
    {
        Ball.Caught += OnCaught;
        Ball.BallReset += OnBallReset;
    }

    void OnDisable()
    {
        Ball.Caught -= OnCaught;
        Ball.BallReset -= OnBallReset;
        ReleaseTaker();
        Active = false;
        CornerActive = false;
        HelperAllowed = false;
        restricting = false;
        throwInTaker = null;
        graceUntil = -1f;
    }

    void FixedUpdate()
    {
        if (ProtectedTaker != null && !CornerActive && !ProtectedTaker.HasBall) ReleaseTaker();

        if (Active || ball == null || ball.InNet || !ball.HasLastTouch) return;
        if (!Playing()) return;

        Vector2 p = ball.transform.position;

        if (throwInTaker != null)
        {
            if (ball.Owner == throwInTaker) return;
            throwInTaker = null;
            graceUntil = Time.time + throwInGrace;
        }

        if (graceUntil > 0f)
        {
            if (IsInside(p, 0f) || ball.Owner != null) graceUntil = -1f;
            else if (Time.time < graceUntil) return;
            else graceUntil = -1f;
        }

        if (ball.Owner != null && !heldBallCanGoOut) return;

        if (IsInside(p, outMargin)) return;

        if (IsCorner(p)) StartCoroutine(HandleCorner(p));
        else StartCoroutine(HandleOut(p));
    }

    bool IsInside(Vector2 p, float margin)
    {
        return Mathf.Abs(p.x) <= fieldLength / 2f + margin &&
               Mathf.Abs(p.y) <= fieldWidth / 2f + margin;
    }

    bool IsCorner(Vector2 p)
    {
        if (GoalRestart.Active) return false;
        if (Mathf.Abs(p.x) <= fieldLength / 2f + outMargin) return false;

        foreach (Goal g in Goal.All)
            if (Mathf.Sign(g.transform.position.x) == Mathf.Sign(p.x))
                return g.defendingTeam == ball.LastTouchTeam;
        return false;
    }

    // ---------- Uzribis ----------

    IEnumerator HandleOut(Vector2 exitPoint)
    {
        Active = true;
        bool duringGoalRestart = GoalRestart.Active;
        throwInTaker = null;
        graceUntil = -1f;

        if (ball.Owner != null) ball.ThrowIn(exitPoint, 0f);

        ball.PickupLocked = true;

        if (!duringGoalRestart)
        {
            AwardedTeam = Other(ball.LastTouchTeam);
            ball.RestrictPickup = true;
            ball.AllowedTeam = AwardedTeam;
            restricting = true;

            GameSounds.PlayWhistle();
            if (hud != null) hud.ShowMessage(outText, restartDelay + 0.5f);
        }

        yield return new WaitForSeconds(restartDelay);

        float maxX = fieldLength / 2f - insideOffset;
        float maxY = fieldWidth / 2f - insideOffset;
        Vector2 spot = new Vector2(Mathf.Clamp(exitPoint.x, -maxX, maxX),
                                   Mathf.Clamp(exitPoint.y, -maxY, maxY));

        ball.ThrowIn(spot, 0f);
        ball.PickupLocked = false;
        Active = false;
    }

    // ---------- Kampinis ----------

    IEnumerator HandleCorner(Vector2 exitPoint)
    {
        Active = true;
        CornerActive = true;
        CornerRadius = cornerRadius;
        throwInTaker = null;
        graceUntil = -1f;
        helperUsed = false;
        ReleaseTaker();

        TeamSide defenders = ball.LastTouchTeam;
        CornerTeam = Other(defenders);
        float ySide = exitPoint.y >= 0f ? 1f : -1f;
        CornerSpot = new Vector2(Mathf.Sign(exitPoint.x) * fieldLength / 2f, ySide * fieldWidth / 2f);
        CornerFace = new Vector2(CornerSpot.x * 0.6f, 0f);

        if (ball.Owner != null) ball.ThrowIn(exitPoint, 0f);

        ball.RestrictPickup = true;
        ball.AllowedTeam = CornerTeam;

        GameSounds.PlayWhistle();
        if (hud != null) hud.ShowMessage(cornerText, 1.5f);

        float raisedSince = -1f;
        while (true)
        {
            yield return new WaitForFixedUpdate();

            if (!Playing()) { ReleaseTaker(); EndCorner(); yield break; }

            BallHandler owner = ball.Owner;

            if (owner == null)
            {
                HelperAllowed = !helperUsed && DefenderMuchCloser(defenders);
                ball.AllowedTeam = HelperAllowed ? defenders : CornerTeam;
            }

            if (owner != null && owner.team == CornerTeam && owner != ProtectedTaker) SetTaker(owner);
            if (ProtectedTaker != null && owner != ProtectedTaker) ReleaseTaker();

            bool ready = ProtectedTaker != null && MoveTakerToCorner();
            ball.ShowRaised = ready;

            if (ready)
            {
                if (raisedSince < 0f) raisedSince = Time.time;
                if (Time.time - raisedSince >= cornerRaiseTime) break;
            }
            else raisedSince = -1f;
        }

        GameSounds.PlayWhistle();
        if (rules != null) rules.StartPossession(CornerTeam);
        throwInTaker = ProtectedTaker;
        EndCorner();
    }

    void SetTaker(BallHandler h)
    {
        ReleaseTaker();
        ProtectedTaker = h;
        takerRb = h.GetComponent<Rigidbody2D>();
        takerOldConstraints = takerRb.constraints;
        takerArrived = false;
    }

    bool MoveTakerToCorner()
    {
        if (!takerArrived)
        {
            takerRb.linearVelocity = Vector2.zero;
            Vector2 next = Vector2.MoveTowards(takerRb.position, CornerSpot, takerMoveSpeed * Time.fixedDeltaTime);
            takerRb.MovePosition(next);

            if (Vector2.Distance(next, CornerSpot) < 0.05f)
            {
                takerArrived = true;
                takerRb.constraints = takerOldConstraints | RigidbodyConstraints2D.FreezePosition;
            }
        }

        float target = FaceAngle(CornerFace - CornerSpot);
        takerRb.angularVelocity = 0f;
        float rot = Mathf.MoveTowardsAngle(takerRb.rotation, target, takerTurnSpeed * Time.fixedDeltaTime);
        takerRb.MoveRotation(rot);

        return takerArrived && Mathf.Abs(Mathf.DeltaAngle(rot, target)) < 3f;
    }

    void ReleaseTaker()
    {
        if (takerRb != null) takerRb.constraints = takerOldConstraints;
        takerRb = null;
        takerArrived = false;
        ProtectedTaker = null;
    }

    static float FaceAngle(Vector2 dir)
    {
        return Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg;
    }

    void EndCorner()
    {
        ball.ShowRaised = false;
        ball.RestrictPickup = false;
        HelperAllowed = false;
        CornerActive = false;
        Active = false;
    }

    bool DefenderMuchCloser(TeamSide defenders)
    {
        Vector2 b = ball.transform.position;
        float bestDef = float.MaxValue;
        float bestAtt = float.MaxValue;

        foreach (BallHandler h in BallHandler.All)
        {
            if (h == null || h.IsCapsized) continue;
            float d = Vector2.Distance(h.transform.position, b);

            if (h.team == defenders)
            {
                if (h.playerControlled) continue;
                Goalkeeper gk = h.GetComponent<Goalkeeper>();
                if (gk != null && gk.IsGoalkeeping) continue;
                bestDef = Mathf.Min(bestDef, d);
            }
            else bestAtt = Mathf.Min(bestAtt, d);
        }
        return bestDef + helpMargin < bestAtt;
    }

    // ---------- Ivykiai ----------

    void OnCaught(BallHandler handler)
    {
        if (restricting && handler.team == AwardedTeam)
        {
            ball.RestrictPickup = false;
            restricting = false;
            throwInTaker = handler;
        }

        if (CornerActive && handler.team != CornerTeam) helperUsed = true;
    }

    void OnBallReset()
    {
        if (CornerActive)
        {
            StopAllCoroutines();
            EndCorner();
        }
        ReleaseTaker();
        if (restricting) ball.RestrictPickup = false;
        restricting = false;
        throwInTaker = null;
        graceUntil = -1f;
    }

    static bool Playing()
    {
        return GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing;
    }

    static TeamSide Other(TeamSide t)
    {
        return t == TeamSide.A ? TeamSide.B : TeamSide.A;
    }
}