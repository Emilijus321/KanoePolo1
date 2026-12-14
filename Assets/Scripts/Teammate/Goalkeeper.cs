using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BallHandler))]
[RequireComponent(typeof(Rigidbody2D))]
public class Goalkeeper : MonoBehaviour
{
    public static readonly List<Goalkeeper> All = new List<Goalkeeper>();

    [Header("Tapimas vartininku (G)")]
    public float enterDistance = 4f;      
    public bool startInGoal = false;       

    [Header("Padetis po vartais")]
    public float distanceFromLine = 0.3f;
    public float moveSpeed = 3f;
    public float rotateSpeed = 180f;

    [Header("Atmusimo zona")]
    public float blockHalfWidth = 0.45f;   
    public float blockMinHeight = 1.3f;
    public float blockMaxHeight = 3.2f;
    [Range(0f, 1f)] public float otherSaveChance = 0.9f;
    public float reboundSpeed = 4f;

    [Header("Atmusimo kryptis")]
    public float deflectAngle = 70f;                        
    [Range(0f, 1f)] public float sidewaysChance = 0.5f;      
    public Vector2 sidewaysAngle = new Vector2(100f, 110f); 
    public float sidewaysSpeed = 7f;

    float blockCooldownUntil;

    [Header("Metimu atmusimo tikimybe (X = is arti, Y = is toli)")]
    public float closeDistance = 3f;
    public float farDistance = 12f;
    [Range(0f, 1f)] public float minSaveChance = 0.2f;
    public float saveMultiplier = 1f;
    [Range(0f, 1f)] public float maxSaveChance = 0.95f;
    public Vector2 perfectSave = new Vector2(0.20f, 0.50f);
    public Vector2 goodSave = new Vector2(0.35f, 0.65f);
    public Vector2 okSave = new Vector2(0.50f, 0.80f);
    public Vector2 lateSave = new Vector2(0.60f, 0.85f);
    public Vector2 poorSave = new Vector2(0.90f, 0.95f);

    public Animator animator;

    public bool IsGoalkeeping { get; private set; }
    public bool InPosition { get; private set; }
    public Goal DefendedGoal { get; private set; }
    public bool LocksMovement => IsGoalkeeping && !handler.HasBall;

    BallHandler handler;
    Rigidbody2D rb;
    bool animParam;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        handler = GetComponent<BallHandler>();
        rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == "IsGoalkeeping") animParam = true;
        }
    }

    void Start()
    {
        if (startInGoal) StartGoalkeeping(true);
    }

    void Update()
    {
        if (PauseMenu.IsPaused) return;

        if (handler.playerControlled && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            if (IsGoalkeeping) StopGoalkeeping();
            else StartGoalkeeping(false);
        }

        if (IsGoalkeeping && DefendedGoal != null && DefendedGoal.defendingTeam != handler.team)
        {
            StopGoalkeeping();
            if (startInGoal) StartGoalkeeping(true);
        }

        if (animParam)
            animator.SetBool("IsGoalkeeping", LocksMovement && !handler.IsCapsized);
    }

    public bool StartGoalkeeping(bool ignoreDistance)
    {
        Goal own = FindOwnGoal();
        if (own == null) return false;

        if (!ignoreDistance && Vector2.Distance(rb.position, own.transform.position) > enterDistance)
        {
            Debug.Log(name + ": per toli nuo savo vartu, kad taptum vartininku");
            return false;
        }

        DefendedGoal = own;
        IsGoalkeeping = true;
        InPosition = false;
        return true;
    }

    public void StopGoalkeeping()
    {
        IsGoalkeeping = false;
        InPosition = false;
        DefendedGoal = null;
    }

    Goal FindOwnGoal()
    {
        foreach (Goal g in Goal.All)
            if (g.defendingTeam == handler.team) return g;
        return null;
    }

    Vector2 GuardPosition()
    {
        Vector2 c = DefendedGoal.transform.position;
        float outward = Mathf.Sign(c.x);
        return new Vector2(c.x - outward * distanceFromLine, c.y);
    }

    void FixedUpdate()
    {
        if (!LocksMovement || DefendedGoal == null)
        {
            InPosition = false;
            return;
        }

        Vector2 target = GuardPosition();
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.MovePosition(Vector2.MoveTowards(rb.position, target, moveSpeed * Time.fixedDeltaTime));

        float outward = Mathf.Sign(DefendedGoal.transform.position.x);
        float wanted = outward < 0f ? 90f : -90f;
        float newRotation = Mathf.MoveTowardsAngle(rb.rotation, wanted, rotateSpeed * Time.fixedDeltaTime);
        rb.MoveRotation(newRotation);

        InPosition = Vector2.Distance(rb.position, target) < 0.15f &&
                     Mathf.Abs(Mathf.DeltaAngle(newRotation, wanted)) < 10f;
    }

    public float ShotSaveChance(ShotQuality quality, float distance)
    {
        float k = Mathf.InverseLerp(closeDistance, farDistance, distance);
        Vector2 range;
        switch (quality)
        {
            case ShotQuality.Perfect: range = perfectSave; break;
            case ShotQuality.Good: range = goodSave; break;
            case ShotQuality.Ok: range = okSave; break;
            case ShotQuality.Late: range = lateSave; break;
            default: range = poorSave; break;
        }
        return Mathf.Min(maxSaveChance, Mathf.Max(minSaveChance, Mathf.Lerp(range.x, range.y, k)) * saveMultiplier);
    }
    public bool TryBlock(Ball ball, Vector2 from, Vector2 to, float height)
    {
        if (Time.time < blockCooldownUntil) return false;
        if (!LocksMovement || !InPosition || handler.IsCapsized) return false;

        float lineX = rb.position.x;
        float outward = Mathf.Sign(DefendedGoal.transform.position.x);

        if ((from.x - lineX) * (to.x - lineX) > 0f) return false;  
        if ((to.x - from.x) * outward <= 0f) return false;         
        if (height < blockMinHeight || height > blockMaxHeight) return false;

        float t = (lineX - from.x) / (to.x - from.x);
        float crossY = Mathf.Lerp(from.y, to.y, t);

        float chance;
        if (ball.IsShot)
        {
            float mouth = DefendedGoal.HalfWidthWorld - DefendedGoal.frameThickness;
            if (Mathf.Abs(crossY - DefendedGoal.transform.position.y) > mouth) return false;
            chance = ShotSaveChance(ball.ShotQuality, ball.ShotDistance);
        }
        else
        {
            if (Mathf.Abs(crossY - rb.position.y) > blockHalfWidth) return false;
            chance = otherSaveChance;
        }

        if (Random.value > chance)
        {
            Debug.Log($"Vartininkas nespejo ({ball.ShotQuality}, {ball.ShotDistance:F1} m, atmusimo tikimybe {chance:P0})");
            return false;
        }

        Vector2 velocity = DeflectVelocity(outward, crossY);
        blockCooldownUntil = Time.time + 0.4f;
        ball.Deflect(new Vector2(lineX - outward * 0.15f, crossY), velocity, 1f, handler);
        Debug.Log($"{name} atmuse metima! (tikimybe {chance:P0})");
        return true;
    }

    Vector2 DeflectVelocity(float outward, float crossY)
    {
        float angle, side, speed;

        if (Random.value < sidewaysChance)
        {
            angle = Random.Range(sidewaysAngle.x, sidewaysAngle.y);
            float fromCenter = crossY - DefendedGoal.transform.position.y;
            side = Mathf.Abs(fromCenter) > 0.05f ? Mathf.Sign(fromCenter) : (Random.value < 0.5f ? -1f : 1f);
            speed = sidewaysSpeed;
        }
        else
        {
            angle = Random.Range(0f, deflectAngle);
            side = Random.value < 0.5f ? -1f : 1f;
            speed = reboundSpeed;
        }

        float a = angle * Mathf.Deg2Rad;
        return new Vector2(-outward * Mathf.Cos(a), side * Mathf.Sin(a)) * speed;
    }

    public static Goalkeeper FindDefending(Goal goal)
    {
        foreach (Goalkeeper gk in All)
            if (gk.DefendedGoal == goal && gk.LocksMovement && gk.InPosition) return gk;
        return null;
    }
    public static Vector2 GetShotTarget(Goal goal, Vector2 shooterPosition)
    {
        Vector2 center = goal.transform.position;
        Goalkeeper gk = FindDefending(goal);
        if (gk == null) return center;

        float postInner = goal.HalfWidthWorld - goal.frameThickness;
        float gkY = gk.rb.position.y - center.y;
        float upperGap = postInner - (gkY + gk.blockHalfWidth);
        float lowerGap = (gkY - gk.blockHalfWidth) + postInner;

        if (upperGap <= 0f && lowerGap <= 0f) return center;

        float upperY = (gkY + gk.blockHalfWidth + postInner) * 0.5f;
        float lowerY = (gkY - gk.blockHalfWidth - postInner) * 0.5f;

        float y;
        if (Mathf.Abs(upperGap - lowerGap) < 0.05f)
            y = shooterPosition.y > center.y ? lowerY : upperY;
        else
            y = upperGap > lowerGap ? upperY : lowerY;

        return new Vector2(center.x, center.y + y);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Vector3 p = transform.position;
        Gizmos.DrawLine(p + Vector3.up * blockHalfWidth, p - Vector3.up * blockHalfWidth);
    }
}
