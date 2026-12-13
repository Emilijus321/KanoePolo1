using UnityEngine;

[RequireComponent(typeof(BallHandler))]
[RequireComponent(typeof(KayakController))]
public class PlayerAI : MonoBehaviour
{
    [Header("Plaukimas")]
    public float arriveRadius = 0.8f;
    public float slowRadius = 4f;
    public float brakeFactor = 1.2f;
    public float steerAngle = 30f;
    public float faceTolerance = 10f;
    public float holdTolerance = 0.35f;

    [Header("Kliuciu apiplaukimas")]
    public float avoidDistance = 3f;
    public float avoidWidth = 1.4f;
    public float avoidStrength = 1.2f;
    public float stuckSpeed = 0.3f;
    public float stuckTime = 1f;
    public float backOffTime = 0.6f;

    [Header("Spaudimas")]
    public float capsizeTriesPerSecond = 1.2f;

    [Header("Vartininkas")]
    public float keeperEnterDistance = 1f;
    public float keeperFaceTolerance = 25f;

    [Header("Sprintas")]
    public float chaseSprintDistance = 4f;
    public float pressSprintDistance = 5f;
    public float moveSprintDistance = 10f;
    [Range(0f, 1f)] public float moveSprintMinMain = 0.3f;

    public BallHandler Handler { get; private set; }
    public bool IsAIControlled => Handler != null && !Handler.playerControlled;
    public bool IsKeeping => keeper != null && keeper.IsGoalkeeping;
    public bool HasPlan => plan != Plan.None;
    public Fatigue Fatigue => fatigue;
    public float CaughtAt { get; private set; } = -1f;
    public float HoldDelay { get; set; } = -1f;

    enum Mode { Idle, Move, Chase, Push, Press }
    enum Plan { None, Pass, Shoot, Dribble }

    KayakController kayak;
    CapsizeController capsize;
    Goalkeeper keeper;
    Rigidbody2D rb;
    Fatigue fatigue;

    bool active;
    bool tight;
    bool hadBall;
    bool arrived;
    Mode mode = Mode.Idle;
    Vector2 target;
    Vector2 faceTarget;
    Transform pushTarget;
    Vector2 pushOffset;
    BallHandler pressTarget;

    Plan plan = Plan.None;
    BallHandler passTarget;
    bool passLob;
    Vector2 planAim;
    float planValue;
    float planStart;

    bool rushingToGoal;
    bool hasHoldFace;
    Vector2 holdFace;
    float stuckTimer;
    float backOffUntil = -1f;
    float backOffTurn;

    Vector2 Forward => -transform.up;
    Vector2 Pos => transform.position;

    void Awake()
    {
        Handler = GetComponent<BallHandler>();
        kayak = GetComponent<KayakController>();
        capsize = GetComponent<CapsizeController>();
        keeper = GetComponent<Goalkeeper>();
        rb = GetComponent<Rigidbody2D>();
        fatigue = GetComponent<Fatigue>();
    }

    // ---------- TeamAI komandos ----------

    public void SetActive(bool on)
    {
        if (active && !on && IsAIControlled) kayak.SetAIInput(0f, 0f);
        if (!on) { mode = Mode.Idle; plan = Plan.None; }
        active = on;
    }

    public void MoveTo(Vector2 position, Vector2 face)
    {
        if (mode != Mode.Move || Vector2.Distance(position, target) > 1.5f) arrived = false;
        mode = Mode.Move;
        target = position;
        faceTarget = face;
        tight = false;
    }

    public void Hold(Vector2 position, Vector2 face)
    {
        MoveTo(position, face);
        tight = true;
    }

    public void Chase(Vector2 ballPosition) { mode = Mode.Chase; target = ballPosition; arrived = false; }
    public void Push(Transform defender, Vector2 approachOffset) { mode = Mode.Push; pushTarget = defender; pushOffset = approachOffset; arrived = false; }
    public void Press(BallHandler carrier) { mode = Mode.Press; pressTarget = carrier; arrived = false; }
    public void BackOff()
    {
        backOffUntil = Time.time + backOffTime;
        backOffTurn = Random.value < 0.5f ? -1f : 1f;
    }

    public void Goalkeep(bool on)
    {
        if (keeper == null) return;

        if (!on)
        {
            rushingToGoal = false;
            if (keeper.IsGoalkeeping) keeper.StopGoalkeeping();
            return;
        }

        if (keeper.IsGoalkeeping)
        {
            rushingToGoal = false;
            return;
        }

        Goal own = OwnGoal();
        if (own == null) return;

        Vector2 g = own.transform.position;
        float outward = Mathf.Sign(g.x);
        Vector2 guard = new Vector2(g.x - outward * keeper.distanceFromLine, g.y);
        Vector2 fieldPoint = new Vector2(g.x - outward * 10f, g.y);

        bool close = Vector2.Distance(Pos, guard) <= keeperEnterDistance;
        bool facingField = Vector2.Angle(Forward, fieldPoint - Pos) <= keeperFaceTolerance;

        if (close && facingField)
        {
            rushingToGoal = false;
            keeper.StartGoalkeeping(true);
            return;
        }

        rushingToGoal = !close;
        Hold(close ? Pos : guard, fieldPoint);
    }

    Goal OwnGoal()
    {
        foreach (Goal g in Goal.All)
            if (g.defendingTeam == Handler.team) return g;
        return null;
    }

    public void FaceWhileHolding(Vector2 point) { hasHoldFace = true; holdFace = point; }

    public void PlanPass(BallHandler mate, bool lob) { plan = Plan.Pass; passTarget = mate; passLob = lob; planStart = Time.time; }
    public void PlanShoot(Vector2 goalPosition, float meter) { plan = Plan.Shoot; planAim = goalPosition; planValue = meter; planStart = Time.time; }
    public void PlanDribble(Vector2 towards, float power) { plan = Plan.Dribble; planAim = towards; planValue = power; planStart = Time.time; }

    // ---------- Vykdymas ----------

    void Update()
    {
        if (Handler.HasBall && !hadBall) { CaughtAt = Time.time; HoldDelay = -1f; plan = Plan.None; }
        if (!Handler.HasBall) plan = Plan.None;
        hadBall = Handler.HasBall;
        kayak.SetAISprint(false);

        if (!active || !IsAIControlled || PauseMenu.IsPaused) return;
        if (capsize != null && capsize.IsCapsized) return;
        if (keeper != null && keeper.LocksMovement) return;

        if (Handler.HasBall && !Handler.BallOnDeck) { ExecutePlan(); hasHoldFace = false; return; }

        kayak.SetAISprint(WantsSprint());

        switch (mode)
        {
            case Mode.Move: DoMove(); break;
            case Mode.Chase: DriveTo(target, 1f); break;
            case Mode.Push: DoPush(); break;
            case Mode.Press: DoPress(); break;
            default: kayak.SetAIInput(0f, 0f); break;
        }
    }

    bool WantsSprint()
    {
        switch (mode)
        {
            case Mode.Chase:
                return Vector2.Distance(Pos, target) > chaseSprintDistance;
            case Mode.Press:
                return pressTarget != null && Vector2.Distance(Pos, pressTarget.ReachCenter) > pressSprintDistance;
            case Mode.Move:
                if (arrived) return false;
                if (rushingToGoal) return Vector2.Distance(Pos, target) > 3f;
                if (fatigue != null && fatigue.Main < moveSprintMinMain) return false;
                return Vector2.Distance(Pos, target) > moveSprintDistance;
        }
        return false;
    }

    void DoMove()
    {
        Vector2 to = target - Pos;
        float dist = to.magnitude;

        float enter = tight ? holdTolerance : arriveRadius;
        float leave = tight ? holdTolerance * 2f : arriveRadius * 2.5f;
        if (arrived && dist > leave) arrived = false;
        if (!arrived && dist <= enter) arrived = true;

        if (arrived)
        {
            float a = Vector2.SignedAngle(Forward, faceTarget - Pos);
            float brake = Vector2.Dot(rb.linearVelocity, Forward) > 0.5f ? -0.4f : 0f;
            kayak.SetAIInput(brake, Mathf.Clamp(a / steerAngle, -1f, 1f) * 0.6f);
            return;
        }

        float closing = Vector2.Dot(rb.linearVelocity, to / Mathf.Max(dist, 0.01f));
        if (dist < slowRadius && closing > dist * brakeFactor)
        {
            float a = Vector2.SignedAngle(Forward, to);
            kayak.SetAIInput(-0.5f, Mathf.Clamp(a / steerAngle, -1f, 1f));
            return;
        }

        DriveTo(target, Mathf.Clamp(dist / slowRadius, 0.35f, 1f));
    }

    void DriveTo(Vector2 position, float speed, Transform ignore = null)
    {
        if (Time.time < backOffUntil)
        {
            kayak.SetAIInput(-0.8f, backOffTurn);
            return;
        }
        Vector2 to = position - Pos;
        float angle = Vector2.SignedAngle(Forward, to);
        float abs = Mathf.Abs(angle);
        float turn = Mathf.Clamp(angle / steerAngle, -1f, 1f);
        float forward;

        if (abs < 45f) forward = speed;
        else if (abs > 135f && to.magnitude < 4f)
        {
            forward = -0.7f;
            turn = -Mathf.Clamp((180f - abs) * Mathf.Sign(angle) / steerAngle, -1f, 1f);
        }
        else forward = 0.2f;

        if (forward > 0f && to.magnitude > 1.5f)
            turn = Mathf.Clamp(turn + AvoidTurn(ignore), -1f, 1f);

        if (forward > 0.3f && rb.linearVelocity.magnitude < stuckSpeed)
        {
            stuckTimer += Time.deltaTime;
            if (stuckTimer > stuckTime)
            {
                stuckTimer = 0f;
                backOffUntil = Time.time + backOffTime;
                backOffTurn = turn >= 0f ? -1f : 1f;
            }
        }
        else stuckTimer = 0f;

        kayak.SetAIInput(forward, turn);
    }

    float AvoidTurn(Transform ignore)
    {
        Vector2 fwd = Forward;
        Vector2 left = new Vector2(-fwd.y, fwd.x);
        float steer = 0f;

        foreach (BallHandler h in BallHandler.All)
        {
            if (h == null || h == Handler || h.transform == ignore) continue;
            Vector2 rel = (Vector2)h.transform.position - Pos;
            float ahead = Vector2.Dot(rel, fwd);
            if (ahead <= 0f || ahead > avoidDistance) continue;
            float side = Vector2.Dot(rel, left);
            if (Mathf.Abs(side) > avoidWidth) continue;
            steer += (side >= 0f ? -1f : 1f) * (1f - ahead / avoidDistance);
        }
        return Mathf.Clamp(steer * avoidStrength, -1f, 1f);
    }

    void DoPush()
    {
        if (pushTarget == null) { kayak.SetAIInput(0f, 0f); return; }
        Vector2 defender = pushTarget.position;
        Vector2 approach = defender + pushOffset;
        bool inPosition = Vector2.Distance(Pos, approach) <= 1.2f || Vector2.Distance(Pos, defender) <= 2.2f;
        DriveTo(inPosition ? defender : approach, 1f, pushTarget);
    }

    void DoPress()
    {
        if (pressTarget == null || !pressTarget.HasBall) { kayak.SetAIInput(0f, 0f); return; }
        DriveTo(pressTarget.ReachCenter, 1f, pressTarget.transform);
        if (capsize != null && Random.value < capsizeTriesPerSecond * Time.deltaTime)
            capsize.TryCapsizeNearest();
    }

    void ExecutePlan()
    {
        if (plan == Plan.None)
        {
            if (hasHoldFace)
            {
                float a = Vector2.SignedAngle(Forward, holdFace - Pos);
                kayak.SetAIInput(0f, Mathf.Clamp(a / steerAngle, -1f, 1f));
            }
            else kayak.SetAIInput(0f, 0f);
            return;
        }
        if (plan == Plan.Pass && passTarget == null) { plan = Plan.None; return; }

        Vector2 aimAt = plan == Plan.Pass ? passTarget.ReachCenter : planAim;
        float angle = Vector2.SignedAngle(Forward, aimAt - Pos);
        kayak.SetAIInput(0f, Mathf.Clamp(angle / steerAngle, -1f, 1f));

        if (Mathf.Abs(angle) <= faceTolerance)
        {
            kayak.SetAIInput(0f, 0f);
            if (plan == Plan.Pass) Handler.Pass(passLob);
            else if (plan == Plan.Shoot) Handler.Shoot(planValue);
            else Handler.Dribble(planValue);
            plan = Plan.None;
        }
        else if (Time.time - planStart > 3f) plan = Plan.None;
    }
}