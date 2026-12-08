using UnityEngine;

// Vieno zaidejo "rankos": vykdo TeamAI komandas (plaukti, stumti, pulti, perduoti, mesti).
[RequireComponent(typeof(BallHandler))]
[RequireComponent(typeof(KayakController))]
public class PlayerAI : MonoBehaviour
{
    [Header("Plaukimas")]
    public float arriveRadius = 0.8f;     // kaip arti tikslo laikoma "atplaukiau"
    public float slowRadius = 4f;         // nuo kokio atstumo pradeda leteti
    public float brakeFactor = 1.2f;      // stabdo, jei greitis didesnis uz atstuma * sis skaicius
    public float steerAngle = 30f;        // kaip staigiai sukasi
    public float faceTolerance = 10f;     // kiek laipsniu leidziama nukrypti pries perduodant / metant
    public float holdTolerance = 0.35f;

    [Header("Spaudimas")]
    public float capsizeTriesPerSecond = 1.2f;

    public BallHandler Handler { get; private set; }
    public bool IsAIControlled => Handler != null && !Handler.playerControlled;
    public bool IsKeeping => keeper != null && keeper.IsGoalkeeping;
    public bool HasPlan => plan != Plan.None;
    public float CaughtAt { get; private set; } = -1f;
    public float HoldDelay { get; set; } = -1f;

    enum Mode { Idle, Move, Chase, Push, Press }
    enum Plan { None, Pass, Shoot, Dribble }

    KayakController kayak;
    CapsizeController capsize;
    Goalkeeper keeper;
    Rigidbody2D rb;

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

    bool hasHoldFace;
    Vector2 holdFace;

    Vector2 Forward => -transform.up;
    Vector2 Pos => transform.position;

    void Awake()
    {
        Handler = GetComponent<BallHandler>();
        kayak = GetComponent<KayakController>();
        capsize = GetComponent<CapsizeController>();
        keeper = GetComponent<Goalkeeper>();
        rb = GetComponent<Rigidbody2D>();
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

    // Kaip MoveTo, bet vieta laikoma tiksliai: nustumtas iskart grizta
    public void Hold(Vector2 position, Vector2 face)
    {
        MoveTo(position, face);
        tight = true;
    }

    public void Chase(Vector2 ballPosition) { mode = Mode.Chase; target = ballPosition; arrived = false; }
    public void Push(Transform defender, Vector2 approachOffset) { mode = Mode.Push; pushTarget = defender; pushOffset = approachOffset; arrived = false; }
    public void Press(BallHandler carrier) { mode = Mode.Press; pressTarget = carrier; arrived = false; }

    public void Goalkeep(bool on)
    {
        if (keeper == null) return;
        if (on && !keeper.IsGoalkeeping) keeper.StartGoalkeeping(true);
        else if (!on && keeper.IsGoalkeeping) keeper.StopGoalkeeping();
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

        if (!active || !IsAIControlled || PauseMenu.IsPaused) return;
        if (capsize != null && capsize.IsCapsized) return;
        if (keeper != null && keeper.LocksMovement) return;   // vartuose valdo Goalkeeper

        if (Handler.HasBall) { ExecutePlan(); hasHoldFace = false; return; }

        switch (mode)
        {
            case Mode.Move: DoMove(); break;
            case Mode.Chase: DriveTo(target, 1f); break;
            case Mode.Push: DoPush(); break;
            case Mode.Press: DoPress(); break;
            default: kayak.SetAIInput(0f, 0f); break;
        }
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
            // stovi vietoje ir ziuri i kamuoli
            float a = Vector2.SignedAngle(Forward, faceTarget - Pos);
            float brake = Vector2.Dot(rb.linearVelocity, Forward) > 0.5f ? -0.4f : 0f;
            kayak.SetAIInput(brake, Mathf.Clamp(a / steerAngle, -1f, 1f) * 0.6f);
            return;
        }

        // stabdo pries tiksla, kad neprasoktu
        float closing = Vector2.Dot(rb.linearVelocity, to / Mathf.Max(dist, 0.01f));
        if (dist < slowRadius && closing > dist * brakeFactor)
        {
            float a = Vector2.SignedAngle(Forward, to);
            kayak.SetAIInput(-0.5f, Mathf.Clamp(a / steerAngle, -1f, 1f));
            return;
        }

        DriveTo(target, Mathf.Clamp(dist / slowRadius, 0.35f, 1f));
    }

    void DriveTo(Vector2 position, float speed)
    {
        Vector2 to = position - Pos;
        float angle = Vector2.SignedAngle(Forward, to);
        float abs = Mathf.Abs(angle);
        float turn = Mathf.Clamp(angle / steerAngle, -1f, 1f);
        float forward;

        if (abs < 45f) forward = speed;                       // tikslas priekyje - plaukia
        else if (abs > 135f && to.magnitude < 4f)             // arti uz nugaros - atbuline eiga
        {
            forward = -0.7f;
            turn = -Mathf.Clamp((180f - abs) * Mathf.Sign(angle) / steerAngle, -1f, 1f);
        }
        else forward = 0.2f;                                  // pirma atsisuka

        kayak.SetAIInput(forward, turn);
    }

    void DoPush()
    {
        if (pushTarget == null) { kayak.SetAIInput(0f, 0f); return; }
        Vector2 defender = pushTarget.position;
        Vector2 approach = defender + pushOffset;              // vieta gynejo krasto puseje
        bool inPosition = Vector2.Distance(Pos, approach) <= 1.2f || Vector2.Distance(Pos, defender) <= 2.2f;
        DriveTo(inPosition ? defender : approach, 1f);         // pasieke vieta - irkluoja i gyneja
    }

    void DoPress()
    {
        if (pressTarget == null || !pressTarget.HasBall) { kayak.SetAIInput(0f, 0f); return; }
        DriveTo(pressTarget.ReachCenter, 1f);
        if (capsize != null && Random.value < capsizeTriesPerSecond * Time.deltaTime)
            capsize.TryCapsizeNearest();
    }

    void ExecutePlan()
    {
        if (plan == Plan.None)
        {
            // laukia sprendimo; jei nurodyta - atsisuka i ta, kam rengiasi perduoti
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
        else if (Time.time - planStart > 3f) plan = Plan.None;   // nepavyko atsisukti - sprendzia is naujo
    }
}