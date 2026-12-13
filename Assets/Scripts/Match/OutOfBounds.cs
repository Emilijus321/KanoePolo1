using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class OutOfBounds : MonoBehaviour
{
    public static bool Active { get; private set; }
    public static bool SetPieceActive { get; private set; }
    public static TeamSide SetPieceTeam { get; private set; }
    public static Vector2 SetPieceSpot { get; private set; }
    public static Vector2 SetPieceFace { get; private set; }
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
    public float restartDelay = 1f;
    public bool heldBallCanGoOut = true;
    public float throwInGrace = 3f;
    public float clearInside = 1f;
    public string outText = "UZRIBIS!";

    [Header("Kampinis")]
    public string cornerText = "KAMPINIS!";
    public float helpMargin = 1.5f;

    [Header("Metikas")]
    public float deckDelay = 0.6f;
    public float spotInside = 1f;
    public float spotRadius = 1.5f;
    public float faceTolerance = 25f;
    public float raiseTime = 0.6f;
    public float faceDistance = 6f;
    public float goalClearance = 2.5f;
    public float takerMassFactor = 50f;

    BallHandler throwInTaker;
    float graceUntil = -1f;
    bool helperUsed;

    Rigidbody2D takerRb;
    RigidbodyConstraints2D takerOldConstraints;
    float takerOldMass;

    void Awake()
    {
        Active = false;
        SetPieceActive = false;
        HelperAllowed = false;
        ProtectedTaker = null;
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
        SetPieceActive = false;
        HelperAllowed = false;
        throwInTaker = null;
        graceUntil = -1f;
    }

    void FixedUpdate()
    {
        if (ProtectedTaker != null && !SetPieceActive && !ProtectedTaker.HasBall) ReleaseTaker();

        if (Active || ball == null || ball.InNet || !ball.HasLastTouch) return;
        if (!Playing()) return;
        if (GoalRestart.Active) return;

        Vector2 p = ball.transform.position;

        if (throwInTaker != null)
        {
            if (ball.Owner == throwInTaker) return;
            throwInTaker = null;
            graceUntil = Time.time + throwInGrace;
        }

        if (graceUntil > 0f)
        {
            if (IsInside(p, -clearInside) || ball.Owner != null) graceUntil = -1f;
            else if (Time.time < graceUntil) return;
            else graceUntil = -1f;
        }

        if (ball.Owner != null && !heldBallCanGoOut) return;

        if (IsInside(p, outMargin)) return;

        StartCoroutine(HandleSetPiece(p, CheckCorner(p)));
    }

    bool IsInside(Vector2 p, float margin)
    {
        return Mathf.Abs(p.x) <= fieldLength / 2f + margin &&
               Mathf.Abs(p.y) <= fieldWidth / 2f + margin;
    }

    bool CheckCorner(Vector2 p)
    {
        if (Mathf.Abs(p.x) <= fieldLength / 2f + outMargin) return false;

        foreach (Goal g in Goal.All)
            if (Mathf.Sign(g.transform.position.x) == Mathf.Sign(p.x))
                return g.defendingTeam == ball.LastTouchTeam;
        return false;
    }

    // ---------- Uzribis ir kampinis ----------

    IEnumerator HandleSetPiece(Vector2 exitPoint, bool corner, bool foul = false, TeamSide awardedTeam = TeamSide.A, string foulText = null)
    {
        Active = true;
        SetPieceActive = true;
        throwInTaker = null;
        graceUntil = -1f;
        helperUsed = false;
        ReleaseTaker();

        TeamSide lastTouch = foul ? Other(awardedTeam) : ball.LastTouchTeam;
        SetPieceTeam = Other(lastTouch);
        if (foul) ChooseFoulSpot(exitPoint, awardedTeam);
        else ChooseSpot(exitPoint, corner);

        if (ball.Owner != null) ball.ThrowIn(exitPoint, 0f);

        ball.RestrictPickup = true;
        ball.AllowedTeam = SetPieceTeam;

        GameSounds.PlayWhistle();
        if (hud != null) hud.ShowMessage(foul ? foulText : (corner ? cornerText : outText), 1.5f);

        if (!corner)
        {
            ball.PickupLocked = true;
            yield return new WaitForSeconds(restartDelay);
            ball.ThrowIn(SetPieceSpot, 0f);
            ball.PickupLocked = false;
        }

        bool raising = false;
        float raisedSince = -1f;
        float deckAt = -1f;

        while (true)
        {
            yield return new WaitForFixedUpdate();

            if (!Playing()) { ReleaseTaker(); EndSetPiece(); yield break; }

            BallHandler owner = ball.Owner;

            if (owner == null)
            {
                HelperAllowed = corner && !helperUsed && DefenderMuchCloser(lastTouch);
                ball.AllowedTeam = HelperAllowed ? lastTouch : SetPieceTeam;
            }

            if (owner != null && owner.team == SetPieceTeam && owner != ProtectedTaker)
            {
                SetTaker(owner);
                owner.PlayPutOnDeck();
                deckAt = Time.time + deckDelay;
                raising = false;
            }
            if (ProtectedTaker != null && owner != ProtectedTaker)
            {
                ReleaseTaker();
                raising = false;
            }

            if (ProtectedTaker != null && !raising && !ball.OnDeck && Time.time >= deckAt)
                ball.OnDeck = true;

            if (ProtectedTaker != null && !raising && ball.OnDeck && InPosition(ProtectedTaker))
            {
                raising = true;
                raisedSince = Time.time;
                takerRb.linearVelocity = Vector2.zero;
                takerRb.angularVelocity = 0f;
                takerRb.constraints = takerOldConstraints | RigidbodyConstraints2D.FreezeAll;
            }

            ball.ShowRaised = raising;
            if (raising && Time.time - raisedSince >= raiseTime) break;
        }

        ball.OnDeck = false;
        takerRb.constraints = takerOldConstraints | RigidbodyConstraints2D.FreezePosition;
        GameSounds.PlayWhistle();
        if (rules != null) rules.StartPossession(SetPieceTeam);
        throwInTaker = ProtectedTaker;
        EndSetPiece();
    }

    void ChooseSpot(Vector2 exitPoint, bool corner)
    {
        float halfL = fieldLength / 2f - spotInside;
        float halfW = fieldWidth / 2f - spotInside;
        float sx = Mathf.Sign(exitPoint.x);
        float sy = exitPoint.y >= 0f ? 1f : -1f;

        if (corner)
        {
            SetPieceSpot = new Vector2(sx * halfL, sy * halfW);
            SetPieceFace = new Vector2(SetPieceSpot.x * 0.6f, 0f);
        }
        else if (Mathf.Abs(exitPoint.x) > fieldLength / 2f + outMargin)
        {
            float y = Mathf.Clamp(exitPoint.y, -halfW, halfW);
            if (Mathf.Abs(y) < goalClearance) y = sy * goalClearance;
            SetPieceSpot = new Vector2(sx * halfL, y);
            SetPieceFace = SetPieceSpot + new Vector2(-sx * faceDistance, 0f);
        }
        else
        {
            SetPieceSpot = new Vector2(Mathf.Clamp(exitPoint.x, -halfL, halfL), sy * halfW);
            SetPieceFace = SetPieceSpot + new Vector2(0f, -sy * faceDistance);
        }
    }
    public void AwardFreeThrow(TeamSide team, Vector2 spot, string text)
    {
        StopAllCoroutines();
        ReleaseTaker();
        EndSetPiece();
        throwInTaker = null;
        graceUntil = -1f;
        StartCoroutine(HandleSetPiece(spot, false, true, team, text));
    }

    void ChooseFoulSpot(Vector2 spot, TeamSide team)
    {
        float halfL = fieldLength / 2f - spotInside;
        float halfW = fieldWidth / 2f - spotInside;
        SetPieceSpot = new Vector2(Mathf.Clamp(spot.x, -halfL, halfL), Mathf.Clamp(spot.y, -halfW, halfW));

        float dir = 1f;
        foreach (Goal g in Goal.All)
            if (g.defendingTeam != team) dir = Mathf.Sign(g.transform.position.x);
        SetPieceFace = SetPieceSpot + new Vector2(dir * faceDistance, 0f);
    }

    void EndSetPiece()
    {
        ball.ShowRaised = false;
        ball.RestrictPickup = false;
        ball.PickupLocked = false;
        HelperAllowed = false;
        SetPieceActive = false;
        Active = false;
    }

    // ---------- Metikas ----------

    bool InPosition(BallHandler h)
    {
        Vector2 pos = h.transform.position;
        if (!IsInside(pos, 0f)) return false;
        if (Vector2.Distance(pos, SetPieceSpot) > spotRadius) return false;
        Vector2 forward = -h.transform.up;
        return Vector2.Angle(forward, SetPieceFace - SetPieceSpot) <= faceTolerance;
    }

    void SetTaker(BallHandler h)
    {
        ReleaseTaker();
        ProtectedTaker = h;
        takerRb = h.GetComponent<Rigidbody2D>();
        takerOldConstraints = takerRb.constraints;
        takerOldMass = takerRb.mass;
        takerRb.mass = takerOldMass * takerMassFactor;
    }

    void ReleaseTaker()
    {
        if (takerRb != null)
        {
            takerRb.constraints = takerOldConstraints;
            takerRb.mass = takerOldMass;
        }
        takerRb = null;
        ProtectedTaker = null;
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
        if (SetPieceActive && handler.team != SetPieceTeam) helperUsed = true;
    }

    void OnBallReset()
    {
        if (Active)
        {
            StopAllCoroutines();
            EndSetPiece();
        }
        ReleaseTaker();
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