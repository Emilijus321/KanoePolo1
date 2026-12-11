using System.Collections;
using UnityEngine;
public enum ThrowKind { None, Shot, FastPass, LobPass, Dribble, FreeThrow }

[RequireComponent(typeof(Rigidbody2D))]
public class Ball : MonoBehaviour
{
    [Header("Vaizdas")]
    public Transform visual;
    public Transform shadow;
    public Vector2 shadowOffsetPerMeter = new Vector2(0.14f, -0.22f);
    public float scalePerMeter = 0.08f;
    public float spinFactor = 60f;
    public bool hideWhileHeld = true;
    public int normalSortingOrder = 6;
    public int inNetSortingOrder = 4;

    [Header("Fizika")]
    public float gravity = 9.81f;
    public float airDamping = 0.1f;
    public float waterDamping = 2.5f;
    public float bounce = 0.25f;
    public float frameBounce = 0.5f;

    [Header("Purslai")]
    public GameObject splashPrefab;
    public float minSplashSpeed = 2f;

    [Header("Paemimas")]
    public float regrabDelay = 0.5f;
    public float holdHeight = 1.0f;

    [Header("Ribos (vandens plotas)")]
    public Vector2 areaMin = new Vector2(-22f, -14f);
    public Vector2 areaMax = new Vector2(22f, 14f);

    [Header("Ivartis")]
    public float netDepth = 0.35f;
    public float timeInNet = 2f;
    public float outOfNetDistance = 1f; 
    public float raisedHoldHeight = 2.2f;
    public float raiseDuration = 0.6f;
    public float deckHeight = 0.4f;
    public float tossHeight = 1.5f;
    public TeamSide LastTouchTeam { get; private set; }
    public bool HasLastTouch { get; private set; }

    public float Height { get; private set; }
    public float VerticalSpeed { get; private set; }
    public BallHandler Owner { get; private set; }
    public bool InNet { get; private set; }

    public bool IsShot { get; private set; }
    public ShotQuality ShotQuality { get; private set; }
    public float ShotDistance { get; private set; }
    public bool PickupLocked { get; set; }

    public bool RestrictPickup { get; set; }
    public TeamSide AllowedTeam { get; set; }
    public bool ShowRaised { get; set; }
    public ThrowKind Kind { get; private set; }
    public int ThrowId { get; private set; }
    public bool OnDeck { get => onDeck && Owner != null; set => onDeck = value; }

    public static event System.Action<BallHandler> Caught;
    public static event System.Action<Goal> GoalScored;
    public static event System.Action<Goal> FrameHit;
    public static event System.Action BallReset;
    public static event System.Action<BallHandler> Thrown;
    public static event System.Action<BallHandler> Saved;
    public static event System.Action<Vector2, float> Landed;

    Rigidbody2D rb;
    Vector2 lastPosition;
    Vector3 startPosition;
    SpriteRenderer visualRenderer;
    BallHandler blockedHandler;
    float blockedUntil;
    bool touchedWater = true;
    float raiseT;
    bool onDeck;
    bool tossing;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        if (visual != null) visualRenderer = visual.GetComponent<SpriteRenderer>();
        startPosition = transform.position;
        lastPosition = rb.position;
    }

    void FixedUpdate()
    {
        if (InNet || tossing) return;

        if (Owner != null)
        {
            raiseT = Mathf.MoveTowards(raiseT, ShowRaised ? 1f : 0f, Time.fixedDeltaTime / raiseDuration);
            transform.position = HeldPosition();
            Height = Mathf.Lerp(OnDeck ? deckHeight : holdHeight, raisedHoldHeight, raiseT);
            VerticalSpeed = 0f;
            lastPosition = transform.position;
            return;
        }

        UpdateHeight(Time.fixedDeltaTime);
        rb.linearDamping = Height > 0.01f ? airDamping : waterDamping;
        KeepInArea();
        CheckGoals();
        if (!InNet && !PickupLocked) TryPickup();
        lastPosition = rb.position;
    }

    void LateUpdate()
    {
        if (Owner != null)
            transform.position = HeldPosition();

        bool visible = Owner == null || raiseT > 0f || OnDeck || (!hideWhileHeld && !Owner.IsCapsized);
        SetVisible(visual, visible);
        SetVisible(shadow, visible);
        if (visualRenderer != null)
            visualRenderer.sortingOrder = InNet ? inNetSortingOrder : normalSortingOrder;

        if (visual != null)
        {
            visual.localScale = Vector3.one * (1f + Height * scalePerMeter);

            if (Owner == null && !InNet && Height > 0.01f)
                visual.Rotate(0f, 0f, -rb.linearVelocity.magnitude * spinFactor * Time.deltaTime);
        }

        if (shadow != null)
            shadow.localPosition = shadowOffsetPerMeter * Height;
    }

    static void SetVisible(Transform t, bool visible)
    {
        if (t == null) return;
        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = visible;
    }

    void UpdateHeight(float dt)
    {
        if (Height <= 0f && VerticalSpeed <= 0f) return;

        VerticalSpeed -= gravity * dt;
        Height += VerticalSpeed * dt;

        if (Height <= 0f)
        {
            Height = 0f;
            Kind = ThrowKind.None;
            touchedWater = true;
            if (-VerticalSpeed >= minSplashSpeed)
            {
                SpawnSplash();
                Landed?.Invoke(rb.position, -VerticalSpeed);
            }
            VerticalSpeed = VerticalSpeed < -2f ? -VerticalSpeed * bounce : 0f;
            rb.linearVelocity *= 0.6f;
        }
    }

    void SpawnSplash()
    {
        if (splashPrefab == null) return;
        Instantiate(splashPrefab, rb.position, Quaternion.identity);
    }

    void KeepInArea()
    {
        Vector2 p = rb.position;
        Vector2 v = rb.linearVelocity;
        if (p.x < areaMin.x) { p.x = areaMin.x; v.x = Mathf.Abs(v.x) * 0.5f; }
        if (p.x > areaMax.x) { p.x = areaMax.x; v.x = -Mathf.Abs(v.x) * 0.5f; }
        if (p.y < areaMin.y) { p.y = areaMin.y; v.y = Mathf.Abs(v.y) * 0.5f; }
        if (p.y > areaMax.y) { p.y = areaMax.y; v.y = -Mathf.Abs(v.y) * 0.5f; }
        rb.position = p;
        rb.linearVelocity = v;
    }

    void CheckGoals()
    {
        foreach (Goalkeeper gk in Goalkeeper.All)
            if (gk.TryBlock(this, lastPosition, rb.position, Height)) return;

        foreach (Goal goal in Goal.All)
        {
            GoalHit hit = goal.Check(lastPosition, rb.position, Height, out float crossY);

            if (hit == GoalHit.Goal)
            {
                Debug.Log("IVARTIS! Vartai: " + goal.name);
                GoalScored?.Invoke(goal);
                StartCoroutine(StayInNet(goal, crossY));
                return;
            }

            if (hit == GoalHit.Post || hit == GoalHit.TopBar || hit == GoalHit.BottomBar)
            {
                Debug.Log("Kamuolys atsimuse i vartu rema: " + hit);
                FrameHit?.Invoke(goal);
                BounceOffFrame(goal, hit, crossY);
                return;
            }
        }
    }

    void BounceOffFrame(Goal goal, GoalHit hit, float crossY)
    {
        float lineX = goal.transform.position.x;
        float outward = Mathf.Sign(lineX);

        Vector2 v = rb.linearVelocity;
        v.x = -outward * Mathf.Abs(v.x) * frameBounce;

        if (hit == GoalHit.Post)
            v.y += Mathf.Sign(crossY - goal.transform.position.y) * 1.5f;
        else if (hit == GoalHit.TopBar)
            VerticalSpeed = Mathf.Abs(VerticalSpeed) * frameBounce + 1f;
        else
            VerticalSpeed = -Mathf.Abs(VerticalSpeed) * frameBounce - 1f;

        rb.position = new Vector2(lineX - outward * 0.1f, crossY);
        rb.linearVelocity = v;
    }

    IEnumerator StayInNet(Goal goal, float crossY)
    {
        InNet = true;
        float lineX = goal.transform.position.x;
        float outward = Mathf.Sign(lineX);

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        transform.position = new Vector3(lineX + outward * netDepth, crossY, 0f);
        VerticalSpeed = 0f;

        yield return new WaitForSeconds(timeInNet);
        DropInFrontOfGoal(goal);
    }

    public void ResetToCenter()
    {
        StopAllCoroutines();
        tossing = false;
        if (Owner != null) Owner.OnBallLost();
        Owner = null;
        IsShot = false;
        PickupLocked = false;
        HasLastTouch = false;
        InNet = false;
        blockedHandler = null;
        rb.simulated = true;
        transform.position = startPosition;
        rb.position = startPosition;
        rb.linearVelocity = Vector2.zero;
        Height = 0f;
        VerticalSpeed = 0f;
        lastPosition = rb.position;
        BallReset?.Invoke();
    }

    void TryPickup()
    {
        BallHandler best = null;
        float bestDist = float.MaxValue;

        foreach (BallHandler h in BallHandler.All)
        {
            if (!h.CanCatch || h.HasBall) continue;
            if (RestrictPickup && h.team != AllowedTeam) continue;
            if (Height > h.reachHeight) continue;

            if (h == blockedHandler && (!touchedWater || Time.time < blockedUntil)) continue;

            float d = Vector2.Distance(rb.position, h.ReachCenter);
            if (d > h.reachRadius) continue;

            if (d < bestDist) { bestDist = d; best = h; }
        }

        if (best != null) Attach(best);
    }

    void Attach(BallHandler handler)
    {
        Owner = handler;
        raiseT = 0f;
        onDeck = false;
        Kind = ThrowKind.None;
        SetLastTouch(handler);
        IsShot = false;
        rb.simulated = false;
        rb.linearVelocity = Vector2.zero;
        handler.OnBallCaught(this);
        Caught?.Invoke(handler);
    }

    public void DropAt(Vector2 position, BallHandler formerOwner, float blockTime)
    {
        if (Owner != null) Owner.OnBallLost();
        Owner = null;
        IsShot = false;
        transform.position = position;
        rb.simulated = true;
        rb.position = position;
        rb.linearVelocity = Vector2.zero;
        Height = 0f;
        VerticalSpeed = 0f;
        touchedWater = true;
        blockedHandler = formerOwner;
        if (formerOwner != null) SetLastTouch(formerOwner);
        blockedUntil = Time.time + blockTime;
        lastPosition = position;
    }

    public void Release(Vector2 horizontalVelocity, float verticalSpeed, BallHandler thrower, float blockTime = -1f, ThrowKind kind = ThrowKind.FreeThrow)
    {
        Owner = null;
        Kind = kind;
        ThrowId++;
        SetLastTouch(thrower);
        Vector2 start = thrower.HoldPoint.position;
        transform.position = start;
        rb.simulated = true;
        rb.position = start;
        rb.linearVelocity = horizontalVelocity;
        Height = holdHeight;
        VerticalSpeed = verticalSpeed;
        blockedHandler = thrower;
        blockedUntil = Time.time + (blockTime >= 0f ? blockTime : regrabDelay);
        touchedWater = false;
        lastPosition = start;
        Thrown?.Invoke(thrower);
    }

    public void MarkShot(ShotQuality quality, float distance)
    {
        IsShot = true;
        ShotQuality = quality;
        ShotDistance = distance;
    }

    public void Deflect(Vector2 position, Vector2 velocity, float verticalSpeed, BallHandler toucher = null)
    {
        Kind = ThrowKind.None;
        if (toucher != null)
        {
            SetLastTouch(toucher);
            Saved?.Invoke(toucher);
        }
        transform.position = position;
        rb.position = position;
        rb.linearVelocity = velocity;
        VerticalSpeed = verticalSpeed;
        lastPosition = position;
        IsShot = false;
    }

    public void ThrowIn(Vector2 position, float height)
    {
        StopAllCoroutines();
        tossing = false;
        if (Owner != null) Owner.OnBallLost();
        Owner = null;
        IsShot = false;
        InNet = false;
        blockedHandler = null;
        rb.simulated = true;
        transform.position = position;
        rb.position = position;
        rb.linearVelocity = Vector2.zero;
        Height = height;
        VerticalSpeed = 0f;
        touchedWater = false;
        lastPosition = position;
    }
    public void GiveTo(BallHandler handler)
    {
        PickupLocked = false;
        if (Owner == null && handler != null) Attach(handler);
    }
    void DropInFrontOfGoal(Goal goal)
    {
        InNet = false;
        IsShot = false;
        float outward = Mathf.Sign(goal.transform.position.x);
        Vector2 pos = new Vector2(goal.transform.position.x - outward * outOfNetDistance, goal.transform.position.y);

        rb.simulated = true;
        transform.position = pos;
        rb.position = pos;
        rb.linearVelocity = Vector2.zero;
        Height = 0f;
        VerticalSpeed = 0f;
        touchedWater = true;
        blockedHandler = null;
        lastPosition = pos;
    }
    void SetLastTouch(BallHandler h)
    {
        LastTouchTeam = h.team;
        HasLastTouch = true;
    }
    Vector3 HeldPosition()
    {
        Vector3 from = OnDeck ? Owner.DeckPosition : Owner.HoldPoint.position;
        return Vector3.Lerp(from, Owner.RaisedHoldPosition, raiseT);
    }
    public void TossTo(Vector2 target, float duration, BallHandler thrower)
    {
        StartCoroutine(TossRoutine(target, duration, thrower));
    }

    IEnumerator TossRoutine(Vector2 target, float duration, BallHandler thrower)
    {
        Vector2 start = thrower.HoldPoint.position;
        if (Owner != null) Owner.OnBallLost();
        Owner = null;
        SetLastTouch(thrower);
        tossing = true;
        PickupLocked = true;
        rb.simulated = false;

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            transform.position = Vector2.Lerp(start, target, k);
            Height = Mathf.Lerp(holdHeight, 0f, k) + tossHeight * 4f * k * (1f - k);
            yield return null;
        }

        rb.simulated = true;
        transform.position = target;
        rb.position = target;
        rb.linearVelocity = Vector2.zero;
        Height = 0f;
        VerticalSpeed = 0f;
        touchedWater = true;
        blockedHandler = null;
        lastPosition = target;
        tossing = false;
        PickupLocked = false;
    }
}
