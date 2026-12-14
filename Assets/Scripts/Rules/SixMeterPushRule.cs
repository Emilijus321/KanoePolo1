using System.Collections.Generic;
using UnityEngine;

public class SixMeterPushRule : MonoBehaviour
{
    // ---------- Nuorodos ----------
    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;

    // ---------- Taisykle ----------
    [Header("Taisykle")]
    public float foulTime = 2f;
    public float aiBackOffTime = 1f;
    public float gapTolerance = 0.5f;
    public float zone = 6f;
    [Range(-1f, 1f)] public float minAlign = 0.5f;
    public int priority = 2;
    public string text = "Pushing beyond 6 m!";
    public bool debugLog = false;

    class PushTimer
    {
        public float time;
        public float lastSeen;
    }

    readonly Dictionary<(BallHandler, BallHandler), PushTimer> timers = new Dictionary<(BallHandler, BallHandler), PushTimer>();
    readonly List<(BallHandler, BallHandler)> remove = new List<(BallHandler, BallHandler)>();

    void Awake()
    {
        if (ball == null) ball = FindAnyObjectByType<Ball>();
    }

    void FixedUpdate()
    {
        if (FoulManager.Instance == null || !FoulManager.CanCall || !AttackingTeam(out TeamSide attacking))
        {
            timers.Clear();
            return;
        }

        foreach (BallHandler d in BallHandler.All)
        {
            if (!Valid(d) || d.team == attacking) continue;
            Goal own = OwnGoal(d.team);
            if (own == null) continue;

            foreach (BallHandler a in BallHandler.All)
            {
                if (!Valid(a) || a.team != attacking || a.HasBall) continue;
                if (Mathf.Abs(a.transform.position.x - own.transform.position.x) <= zone) continue;
                if (!FoulManager.IsPushing(d, a, minAlign)) continue;

                var key = (d, a);
                if (!timers.TryGetValue(key, out PushTimer pt))
                {
                    pt = new PushTimer();
                    timers[key] = pt;
                }
                pt.time += Time.fixedDeltaTime;
                pt.lastSeen = Time.time;

                if (debugLog) Debug.Log("6 m: " + d.name + " stumia " + a.name + " " + pt.time.ToString("0.00") + " s");

                if (!d.playerControlled && pt.time >= aiBackOffTime)
                {
                    PlayerAI ai = d.GetComponent<PlayerAI>();
                    if (ai != null)
                    {
                        ai.BackOff();
                        timers.Remove(key);
                        continue;
                    }
                }

                if (pt.time >= foulTime)
                {
                    timers.Clear();
                    FoulManager.Instance.Report(new FoulReport
                    {
                        offender = d,
                        victim = a,
                        spot = a.transform.position,
                        text = text,
                        card = true,
                        priority = priority
                    });
                    return;
                }
            }
        }

        remove.Clear();
        foreach (var kv in timers)
            if (Time.time - kv.Value.lastSeen > gapTolerance) remove.Add(kv.Key);
        foreach (var k in remove) timers.Remove(k);
    }

    bool AttackingTeam(out TeamSide team)
    {
        team = TeamSide.A;
        if (ball == null) return false;
        if (ball.Owner != null) { team = ball.Owner.team; return true; }
        if (ball.HasLastTouch) { team = ball.LastTouchTeam; return true; }
        return false;
    }

    static bool Valid(BallHandler h)
    {
        return h != null && h.isActiveAndEnabled && !h.IsCapsized;
    }

    static Goal OwnGoal(TeamSide t)
    {
        foreach (Goal g in Goal.All) if (g.defendingTeam == t) return g;
        return null;
    }
}