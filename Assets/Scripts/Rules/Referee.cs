using System.Collections.Generic;
using UnityEngine;

public class Referee : MonoBehaviour
{
    public static readonly List<Referee> All = new List<Referee>();

    // ---------- Nuorodos ----------
    [Header("Nuorodos")]
    public Ball ball;
    public Animator animator;

    // ---------- Pozicija ----------
    [Header("Pozicija")]
    public bool goalLineOnAttack = true;
    public bool facingBack = false;
    public float goalLineX = 17.5f;
    public float sixMeterX = 11.5f;
    public float walkSpeed = 3.5f;
    public float stopDistance = 0.1f;

    // ---------- Gestai ----------
    [Header("Gestai")]
    public float signalDuration = 1.2f;
    public bool whistleOnGoal = true;

    int attackDir;
    float targetX;
    float busyUntil;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (ball == null) ball = FindAnyObjectByType<Ball>();
        targetX = transform.position.x;
    }

    void OnEnable()
    {
        All.Add(this);
        Ball.GoalScored += OnGoalScored;
    }

    void OnDisable()
    {
        All.Remove(this);
        Ball.GoalScored -= OnGoalScored;
    }

    void Update()
    {
        int dir = AttackDirection();
        if (dir != 0) attackDir = dir;
        if (attackDir != 0) targetX = attackDir * (goalLineOnAttack ? goalLineX : sixMeterX);

        Vector3 p = transform.position;
        float dx = targetX - p.x;
        bool walking = Mathf.Abs(dx) > stopDistance && Time.time >= busyUntil;

        if (walking)
        {
            p.x = Mathf.MoveTowards(p.x, targetX, walkSpeed * Time.deltaTime);
            transform.position = p;
        }

        if (animator == null) return;
        animator.SetBool("FacingBack", facingBack);
        animator.SetBool("Walking", walking);
        animator.SetFloat("MoveX", walking ? Mathf.Sign(dx) : 0f);
    }

    int AttackDirection()
    {
        if (ball == null) return 0;

        TeamSide team;
        if (ball.Owner != null) team = ball.Owner.team;
        else if (ball.HasLastTouch) team = ball.LastTouchTeam;
        else return 0;

        foreach (Goal g in Goal.All)
            if (g.defendingTeam != team) return g.transform.position.x > 0f ? 1 : -1;
        return 0;
    }

    // ---------- Ivykiai ----------
    void OnGoalScored(Goal goal)
    {
        if (whistleOnGoal) Signal("Whistle");
    }

    // ---------- Gestu valdymas ----------
    public void Signal(string trigger)
    {
        if (animator == null) return;
        animator.SetTrigger(trigger);
        busyUntil = Time.time + signalDuration;
    }

    public static void SignalAll(string trigger)
    {
        foreach (Referee r in All) r.Signal(trigger);
    }

    public static Referee Nearest(Vector2 pos)
    {
        Referee best = null;
        float bestDist = float.MaxValue;
        foreach (Referee r in All)
        {
            float d = ((Vector2)r.transform.position - pos).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = r; }
        }
        return best;
    }
}
