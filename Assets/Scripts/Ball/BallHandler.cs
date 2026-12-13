using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public enum ShotQuality { Perfect, Good, Ok, Poor, Late }

public class BallHandler : MonoBehaviour
{
    public static readonly List<BallHandler> All = new List<BallHandler>();
    public static event System.Action<BallHandler> Faked;

    public Transform holdPoint;
    public Animator animator;
    public ShotMeter shotMeter;
    public bool playerControlled = true;
    public TeamSide team = TeamSide.A;

    [Header("Pasiekiamumas")]
    public float reachRadius = 1.1f;
    public float reachHeight = 1.3f;

    [Header("Metimo rodiklis (J)")]
    public float meterFillTime = 0.9f;
    public float lateTime = 0.2f;
    [Range(0f, 1f)] public float perfectFrom = 0.9f;
    [Range(0f, 1f)] public float goodFrom = 0.7f;
    [Range(0f, 1f)] public float okFrom = 0.45f;

    [Header("Metimas i vartus")]
    public float shotSpeed = 14f;
    public float targetHeight = 2.5f;
    public float maxVerticalSpeed = 12f;
    public float aimAngle = 45f;

    [Header("Animacijos ir fake metimas")]
    public float fakeMaxHold = 0.25f;
    public float aiWindUpTime = 0.4f;
    public float shotReleaseDelay = 0.13f;
    public float fastPassReleaseDelay = 0.27f;
    public float lobPassReleaseDelay = 0.45f;
    public float dribbleReleaseDelay = 0.27f;

    [Header("Metimo paklaidos")]
    public float goodHeightError = 0.35f;
    public float goodAngleError = 2f;
    public float okHeightError = 0.75f;
    public float okAngleError = 5f;
    public float lateHeightError = 0.9f;
    public float poorSpeedFactor = 0.55f;

    [Header("Metimas ne i vartus")]
    public float minPassSpeed = 6f;
    public float maxPassSpeed = 14f;
    public float passVerticalSpeed = 2.5f;

    [Header("Vedimas (E)")]
    public float minDribbleDistance = 2f;
    public float maxDribbleDistance = 8f;
    public float dribbleChargeTime = 0.8f;
    public float dribbleVerticalSpeed = 2.5f;

    [Header("Perdavimas (desinys peles – greitas, Q – aukstas)")]
    public float passAngle = 60f;
    public float maxPassDistance = 20f;
    public float fastPassSpeed = 13f;
    public float lobApexHeight = 4f;
    public float catchHeight = 1f;

    public Ball Ball { get; private set; }
    public bool HasBall => Ball != null;
    public bool CanCatch => !releasing && !IsCapsized;
    public Transform HoldPoint => holdPoint != null ? holdPoint : transform;
    public Vector2 ReachCenter => transform.position;
    public bool IsCapsized => capsize != null && capsize.IsCapsized;

    Rigidbody2D rb;
    CapsizeController capsize;
    bool chargingShot;
    bool chargingDribble;
    bool releasing;
    float chargeStart;
    float holdStartTime;
    readonly HashSet<string> animParams = new HashSet<string>();
    bool windUp;

    [Header("Iskeltas kamuolys")]
    public Vector2 raisedHandOffset = new Vector2(0.42f, 1.4f);
    public Vector3 RaisedHoldPosition => transform.TransformPoint(raisedHandOffset);

    [Header("Kamuolys ant ziursto")]
    public Vector2 deckOffset = new Vector2(0f, -0.4f);
    public Vector3 DeckPosition => transform.TransformPoint(deckOffset);
    public bool BallOnDeck => HasBall && Ball.OnDeck;
    public bool IsWindingUp => windUp;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        capsize = GetComponent<CapsizeController>();
        if (animator == null) animator = GetComponent<Animator>();
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                animParams.Add(p.name);
        }
        if (shotMeter != null) shotMeter.SetPerfectZone(perfectFrom);
    }

    void Update()
    {
        if (playerControlled) ReadInput();

        if (windUp && !releasing && (!HasBall || IsCapsized))
        {
            chargingShot = false;
            SetWindUp(false);
            if (shotMeter != null) shotMeter.Hide();
        }

        if (animParams.Contains("HasBall"))
            animator.SetBool("HasBall", HasBall);

        if (animParams.Contains("IsRaisingBall"))
            animator.SetBool("IsRaisingBall", HasBall && Ball.ShowRaised);
    }

    public void PlayPutOnDeck()
    {
        AnimTrigger("PutOnDeck");
    }

    public void PlayPush(bool left)
    {
        AnimTrigger(left ? "PushLeft" : "PushRight");
    }

    void AnimTrigger(string name)
    {
        if (animParams.Contains(name)) animator.SetTrigger(name);
    }

    void SetWindUp(bool on)
    {
        windUp = on;
        if (animParams.Contains("ChargingShot")) animator.SetBool("ChargingShot", on);
    }

    void ReadInput()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !HasBall || releasing || IsCapsized || PauseMenu.IsPaused) return;
        if (OutOfBounds.SetPieceActive && OutOfBounds.ProtectedTaker == this) return;

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame && !chargingDribble && !PointerOverUI())
        {
            chargingShot = true;
            chargeStart = Time.time;
            SetWindUp(true);
        }

        if (chargingShot)
        {
            float held = Time.time - chargeStart;
            float meter = held / meterFillTime;
            if (shotMeter != null) shotMeter.ShowCharging(meter, meter > 1f + lateTime / meterFillTime);

            if (mouse.leftButton.wasReleasedThisFrame)
            {
                chargingShot = false;
                if (held < fakeMaxHold) Fake();
                else Shoot(meter);
            }
        }

        if (kb.eKey.wasPressedThisFrame && !chargingShot)
        {
            chargingDribble = true;
            chargeStart = Time.time;
        }

        if (chargingDribble && kb.eKey.wasReleasedThisFrame)
        {
            chargingDribble = false;
            float power = Mathf.Clamp01((Time.time - chargeStart) / dribbleChargeTime);
            Dribble(power);
        }

        if (!chargingShot && !chargingDribble)
        {
            if (mouse.rightButton.wasPressedThisFrame) Pass(false);
            else if (kb.qKey.wasPressedThisFrame) Pass(true);
        }
    }

    static bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    public void Fake()
    {
        if (!HasBall || releasing || IsCapsized) return;

        chargingShot = false;
        if (shotMeter != null) shotMeter.Hide();
        SetWindUp(false);
        AnimTrigger("ShotFake");
        Faked?.Invoke(this);
    }

    public ShotQuality EvaluateShot(float meter)
    {
        if (meter > 1f + lateTime / meterFillTime) return ShotQuality.Late;
        if (meter >= perfectFrom) return ShotQuality.Perfect;
        if (meter >= goodFrom) return ShotQuality.Good;
        if (meter >= okFrom) return ShotQuality.Ok;
        return ShotQuality.Poor;
    }

    public void Shoot(float meter)
    {
        if (!HasBall || releasing || IsCapsized) return;

        Vector2 dir = -transform.up;
        Goal goal = FindTargetGoal(dir);

        if (goal == null)
        {
            float passSpeed = Mathf.Lerp(minPassSpeed, maxPassSpeed, Mathf.Clamp01(meter));
            if (shotMeter != null) shotMeter.Hide();
            StartCoroutine(ReleaseRoutine(dir * passSpeed, passVerticalSpeed, -1f, ThrowKind.FreeThrow));
            return;
        }

        ShotQuality quality = EvaluateShot(meter);
        if (shotMeter != null) shotMeter.ShowResult(quality);
        Debug.Log("Metimas: " + quality);

        Vector2 from = HoldPoint.position;
        Vector2 aimPoint = Goalkeeper.GetShotTarget(goal, from);
        Vector2 aim = (aimPoint - from).normalized;
        float speed = shotSpeed;
        float heightError = 0f;
        float angleError = 0f;

        switch (quality)
        {
            case ShotQuality.Good:
                heightError = Random.Range(-goodHeightError, goodHeightError);
                angleError = Random.Range(-goodAngleError, goodAngleError);
                break;
            case ShotQuality.Ok:
                heightError = Random.Range(-okHeightError, okHeightError);
                angleError = Random.Range(-okAngleError, okAngleError);
                break;
            case ShotQuality.Late:
                heightError = lateHeightError + Random.Range(0f, 0.4f);
                angleError = Random.Range(-okAngleError, okAngleError);
                break;
            case ShotQuality.Poor:
                speed *= poorSpeedFactor;
                heightError = -targetHeight - 1f;
                break;
        }

        aim = Quaternion.Euler(0f, 0f, angleError) * aim;
        float vz = ComputeVerticalSpeed(goal, aim, speed, targetHeight + heightError);
        Ball.MarkShot(quality, Vector2.Distance(from, goal.transform.position));
        StartCoroutine(ReleaseRoutine(aim * speed, vz, -1f, ThrowKind.Shot));
    }

    public void Dribble(float power)
    {
        if (!HasBall || releasing || IsCapsized) return;

        Vector2 dir = -transform.up;
        float distance = Mathf.Lerp(minDribbleDistance, maxDribbleDistance, power);

        float h0 = Ball.holdHeight;
        float g = Ball.gravity;
        float vz = dribbleVerticalSpeed;
        float flightTime = (vz + Mathf.Sqrt(vz * vz + 2f * g * h0)) / g;

        Vector2 kayakVelocity = rb != null ? rb.linearVelocity : Vector2.zero;
        Vector2 velocity = kayakVelocity + dir * (distance / flightTime);
        StartCoroutine(ReleaseRoutine(velocity, vz, -1f, ThrowKind.Dribble));
    }

    public void Pass(bool lob)
    {
        if (!HasBall || releasing || IsCapsized) return;

        Vector2 from = HoldPoint.position;
        Vector2 forward = -transform.up;
        float g = Ball.gravity;
        float h0 = Ball.holdHeight;
        BallHandler target = FindPassTarget(forward);

        if (target == null)
        {
            float freeVz = lob ? Mathf.Sqrt(2f * g * Mathf.Max(0.1f, lobApexHeight - h0)) : passVerticalSpeed;
            float freeSpeed = lob ? fastPassSpeed * 0.6f : fastPassSpeed;
            StartCoroutine(ReleaseRoutine(forward * freeSpeed, freeVz, -1f, lob ? ThrowKind.LobPass : ThrowKind.FastPass));
            return;
        }

        Vector2 to = target.ReachCenter;
        float vz;
        float flightTime;

        if (lob)
        {
            vz = Mathf.Sqrt(2f * g * Mathf.Max(0.1f, lobApexHeight - h0));
            flightTime = (vz + Mathf.Sqrt(vz * vz + 2f * g * (h0 - catchHeight))) / g;
        }
        else
        {
            flightTime = Vector2.Distance(from, to) / fastPassSpeed;
            vz = (catchHeight - h0 + 0.5f * g * flightTime * flightTime) / flightTime;
        }

        Rigidbody2D targetRb = target.GetComponent<Rigidbody2D>();
        if (targetRb != null) to += targetRb.linearVelocity * flightTime;

        Vector2 velocity = (to - from) / flightTime;
        StartCoroutine(ReleaseRoutine(velocity, vz, -1f, lob ? ThrowKind.LobPass : ThrowKind.FastPass));
    }

    BallHandler FindPassTarget(Vector2 forward)
    {
        Vector2 from = HoldPoint.position;
        BallHandler best = null;
        float bestAngle = passAngle;

        foreach (BallHandler h in All)
        {
            if (h == this || h.team != team) continue;

            Vector2 toMate = h.ReachCenter - from;
            float distance = toMate.magnitude;
            if (distance < 1.5f || distance > maxPassDistance) continue;

            float angle = Vector2.Angle(forward, toMate);
            if (angle < bestAngle)
            {
                bestAngle = angle;
                best = h;
            }
        }
        return best;
    }

    IEnumerator ReleaseRoutine(Vector2 horizontalVelocity, float verticalSpeed, float blockTime, ThrowKind kind)
    {
        releasing = true;
        chargingShot = false;
        chargingDribble = false;

        bool shotAnim = kind == ThrowKind.Shot || kind == ThrowKind.FreeThrow;
        if (shotAnim && !windUp && animParams.Contains("ChargingShot"))
        {
            SetWindUp(true);
            yield return new WaitForSeconds(aiWindUpTime);

            if (!HasBall || IsCapsized)
            {
                SetWindUp(false);
                releasing = false;
                yield break;
            }
        }

        SetWindUp(false);
        AnimTrigger(ThrowTrigger(kind));

        yield return new WaitForSeconds(ReleaseDelay(kind));

        if (Ball != null)
        {
            Ball b = Ball;
            Ball = null;
            b.Release(horizontalVelocity, verticalSpeed, this, blockTime, kind);
        }

        yield return new WaitForSeconds(0.3f);
        releasing = false;
    }

    string ThrowTrigger(ThrowKind kind)
    {
        switch (kind)
        {
            case ThrowKind.FastPass: return "FastPass";
            case ThrowKind.LobPass: return "LobPass";
            case ThrowKind.Dribble: return "Dribble";
            default: return "ShotRelease";
        }
    }

    float ReleaseDelay(ThrowKind kind)
    {
        switch (kind)
        {
            case ThrowKind.FastPass: return fastPassReleaseDelay;
            case ThrowKind.LobPass: return lobPassReleaseDelay;
            case ThrowKind.Dribble: return dribbleReleaseDelay;
            default: return shotReleaseDelay;
        }
    }

    Goal FindTargetGoal(Vector2 dir)
    {
        Vector2 from = HoldPoint.position;
        foreach (Goal goal in Goal.All)
        {
            Vector2 toGoal = (Vector2)goal.transform.position - from;
            if (Vector2.Angle(dir, toGoal) <= aimAngle && toGoal.magnitude > 1f)
                return goal;
        }
        return null;
    }

    float ComputeVerticalSpeed(Goal goal, Vector2 dir, float speed, float heightAtLine)
    {
        Vector2 from = HoldPoint.position;
        if (Mathf.Abs(dir.x) < 0.05f) return 0f;

        float distance = (goal.transform.position.x - from.x) / dir.x;
        if (distance <= 0.5f) return 0f;

        float t = distance / speed;
        float vz = (heightAtLine - Ball.holdHeight + 0.5f * Ball.gravity * t * t) / t;
        return Mathf.Clamp(vz, 0f, maxVerticalSpeed);
    }

    public void OnBallCaught(Ball ball)
    {
        Ball = ball;
        chargingShot = false;
        chargingDribble = false;
        holdStartTime = Time.time;
    }

    public void OnBallLost()
    {
        Ball = null;
        chargingShot = false;
        chargingDribble = false;
        if (!releasing) SetWindUp(false);
        if (shotMeter != null) shotMeter.Hide();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, reachRadius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(RaisedHoldPosition, 0.15f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(DeckPosition, 0.15f);
    }
}