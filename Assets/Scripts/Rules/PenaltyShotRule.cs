using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PenaltyShotRule : MonoBehaviour
{
    public static bool Active { get; private set; }

    // ---------- Nuorodos ----------
    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;
    public HUDController hud;

    // ---------- Taisykle ----------
    [Header("Taisykle")]
    public float shootingZone = 6f;
    public int priority = 10;
    public string foulText = "PENALTY SHOT!";

    // ---------- Baudinis ----------
    [Header("Baudinis")]
    public float spotDistance = 4f;
    public float othersBehind = 7f;
    public float lineSpacing = 2.5f;
    public float keeperLine = 0.3f;
    public float fieldHalfWidth = 11.5f;
    public float maxCapsizeWait = 4f;
    public float setupTime = 1.5f;
    public float aiShootDelay = 1f;
    public Vector2 aiMeter = new Vector2(0.65f, 1f);
    public float shootTimeout = 5f;
    public string timeoutText = "Penalty shot not taken!";

    readonly Dictionary<Rigidbody2D, RigidbodyConstraints2D> frozen = new Dictionary<Rigidbody2D, RigidbodyConstraints2D>();
    readonly List<PlayerSwitcher> lockedSwitchers = new List<PlayerSwitcher>();
    Goalkeeper keeperGk;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Active = false;
    }

    void Awake()
    {
        if (ball == null) ball = FindAnyObjectByType<Ball>();
        if (hud == null) hud = FindAnyObjectByType<HUDController>();
    }

    void OnEnable() { CapsizeController.Capsized += OnCapsized; }

    void OnDisable()
    {
        CapsizeController.Capsized -= OnCapsized;
        Release();
        Active = false;
    }

    void Update()
    {
        if (Active && keeperGk != null && keeperGk.isActiveAndEnabled && !keeperGk.IsGoalkeeping)
            keeperGk.StartGoalkeeping(true);
    }

    // ---------- Aptikimas ----------
    void OnCapsized(CapsizeController pusher, CapsizeController target, CapsizeInfo info)
    {
        if (FoulManager.Instance == null || !info.targetHadBall || !info.targetWindingUp) return;

        BallHandler shooter = target.Handler;
        Goal goal = AttackedGoal(shooter.team);
        if (goal == null) return;
        if (Vector2.Distance(shooter.transform.position, goal.transform.position) > shootingZone) return;

        FoulManager.Instance.Report(new FoulReport
        {
            offender = pusher.Handler,
            victim = shooter,
            spot = shooter.transform.position,
            text = foulText,
            card = true,
            penalty = true,
            priority = priority
        });
    }

    // ---------- Baudinio eiga ----------
    public void Begin(BallHandler shooter, string message)
    {
        StopAllCoroutines();
        Release();
        StartCoroutine(Run(shooter, message));
    }

    IEnumerator Run(BallHandler shooter, string message)
    {
        Active = true;
        Goal goal = AttackedGoal(shooter.team);
        if (goal == null || ball == null) { Active = false; yield break; }

        GameSounds.PlayWhistle();
        if (hud != null) hud.ShowMessage(message, 2f);

        if (ball.Owner != null) ball.ThrowIn(ball.transform.position, 0f);
        ball.PickupLocked = true;
        ball.RestrictPickup = true;
        ball.AllowedTeam = shooter.team;

        float waitUntil = Time.time + maxCapsizeWait;
        while (shooter.IsCapsized && Time.time < waitUntil) yield return null;

        LockSwitchers(shooter);

        Vector2 g = goal.transform.position;
        float outward = Mathf.Sign(g.x);
        float faceGoal = outward > 0f ? 90f : -90f;
        BallHandler keeper = FindKeeper(goal);

        List<BallHandler> waiting = new List<BallHandler>();

        foreach (BallHandler h in new List<BallHandler>(BallHandler.All))
        {
            if (h == null || !h.isActiveAndEnabled) continue;
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            if (rb == null) continue;

            KayakController k = h.GetComponent<KayakController>();
            if (k != null) k.SetAIInput(0f, 0f);

            if (h == shooter)
            {
                Place(h, rb, g + new Vector2(-outward * spotDistance, 0f), faceGoal);
                Freeze(rb);
            }
            else if (h == keeper)
            {
                Place(h, rb, g + new Vector2(-outward * keeperLine, 0f), -faceGoal);
                keeperGk = h.GetComponent<Goalkeeper>();
                if (keeperGk != null) keeperGk.StartGoalkeeping(true);
                Freeze(rb);
            }
            else
            {
                if (Mathf.Abs(h.transform.position.x - g.x) < othersBehind) waiting.Add(h);
                Freeze(rb);
            }
        }

        LineUp(waiting, g, outward, faceGoal);

        ball.ThrowIn(shooter.transform.position, 0f);
        ball.GiveTo(shooter);
        ball.RestrictPickup = true;
        ball.AllowedTeam = shooter.team;

        yield return new WaitForSeconds(setupTime);
        if (!Playing()) { Finish(); yield break; }
        GameSounds.PlayWhistle();

        float start = Time.time;
        bool aiShot = false;
        while (shooter.HasBall && Time.time - start < shootTimeout && Playing())
        {
            if (!shooter.playerControlled && !aiShot && Time.time - start >= aiShootDelay)
            {
                aiShot = true;
                shooter.Shoot(Random.Range(aiMeter.x, aiMeter.y));
            }
            yield return null;
        }

        bool timedOut = shooter.HasBall;
        Finish();

        if (timedOut && FoulManager.Instance != null)
            FoulManager.Instance.TurnOver(FoulManager.Other(shooter.team), shooter.transform.position, timeoutText);
    }

    void LineUp(List<BallHandler> players, Vector2 g, float outward, float faceGoal)
    {
        players.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));

        List<float> slots = new List<float>();
        for (int i = 0; slots.Count < players.Count; i++)
        {
            float y = (i + 0.5f) * lineSpacing;
            if (y > fieldHalfWidth - 1f) y = fieldHalfWidth - 1f - (i % 2) * 0.5f;
            slots.Add(-y);
            if (slots.Count < players.Count) slots.Add(y);
        }
        slots.Sort();

        float x = g.x - outward * othersBehind;
        for (int i = 0; i < players.Count; i++)
        {
            Rigidbody2D rb = players[i].GetComponent<Rigidbody2D>();
            Place(players[i], rb, new Vector2(x, g.y + slots[i]), faceGoal);
        }
    }

    void Finish()
    {
        Release();
        if (ball != null)
        {
            ball.RestrictPickup = false;
            ball.PickupLocked = false;
        }
        Active = false;
    }

    void Release()
    {
        foreach (var kv in frozen)
            if (kv.Key != null) kv.Key.constraints = kv.Value;
        frozen.Clear();

        foreach (PlayerSwitcher s in lockedSwitchers)
            if (s != null) s.Locked = false;
        lockedSwitchers.Clear();

        keeperGk = null;
    }

    // ---------- Valdymas ----------
    void LockSwitchers(BallHandler shooter)
    {
        foreach (PlayerSwitcher s in FindObjectsByType<PlayerSwitcher>(FindObjectsSortMode.None))
        {
            if (s == null) continue;
            if (s.team == shooter.team)
            {
                int i = s.players.IndexOf(shooter);
                if (i >= 0) s.Select(i);
            }
            if (!s.Locked)
            {
                s.Locked = true;
                lockedSwitchers.Add(s);
            }
        }
    }

    // ---------- Pagalbiniai ----------
    void Place(BallHandler h, Rigidbody2D rb, Vector2 pos, float angle)
    {
        h.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 0f, angle));
        rb.position = pos;
        rb.rotation = angle;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    void Freeze(Rigidbody2D rb)
    {
        if (!frozen.ContainsKey(rb)) frozen[rb] = rb.constraints;
        rb.constraints = frozen[rb] | RigidbodyConstraints2D.FreezeAll;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    BallHandler FindKeeper(Goal goal)
    {
        foreach (Goalkeeper gk in Goalkeeper.All)
        {
            if (gk == null || !gk.IsGoalkeeping) continue;
            BallHandler h = gk.GetComponent<BallHandler>();
            if (h != null && h.isActiveAndEnabled && h.team == goal.defendingTeam) return h;
        }

        BallHandler best = null;
        float bestDist = float.MaxValue;
        foreach (BallHandler h in BallHandler.All)
        {
            if (h == null || !h.isActiveAndEnabled || h.team != goal.defendingTeam) continue;
            float d = Vector2.Distance(h.transform.position, goal.transform.position);
            if (d < bestDist) { bestDist = d; best = h; }
        }
        return best;
    }

    static Goal AttackedGoal(TeamSide team)
    {
        foreach (Goal g in Goal.All) if (g.defendingTeam != team) return g;
        return null;
    }

    static bool Playing()
    {
        return GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing;
    }
}