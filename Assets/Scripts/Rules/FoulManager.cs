using System.Collections.Generic;
using UnityEngine;

public enum CardType { None, Warning, Yellow, Red }

public struct FoulReport
{
    public BallHandler offender;
    public BallHandler victim;
    public TeamSide awardedTeam;
    public Vector2 spot;
    public string text;
    public bool card;
    public bool penalty;
    public int priority;
}

public class FoulManager : MonoBehaviour
{
    public static FoulManager Instance { get; private set; }
    public static event System.Action<BallHandler, CardType> CardGiven;

    // ---------- Nuorodos ----------
    [Header("Nuorodos (jei tuscia - suras pats)")]
    public OutOfBounds outOfBounds;
    public PenaltyShotRule penaltyRule;

    // ---------- Uzrasai ----------
    [Header("Uzrasai")]
    public string warningText = "ISPEJIMAS";
    public string yellowText = "GELTONA KORTELE";
    public string redText = "RAUDONA KORTELE";

    readonly Dictionary<BallHandler, int> foulCount = new Dictionary<BallHandler, int>();
    FoulReport pending;
    bool hasPending;

    static readonly List<Collider2D> collidersA = new List<Collider2D>();
    static readonly List<Collider2D> collidersB = new List<Collider2D>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        CardGiven = null;
    }

    public static bool CanCall =>
        (GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing) &&
        !GoalRestart.Active && !OutOfBounds.Active && !OutOfBounds.SetPieceActive && !PenaltyShotRule.Active;

    void Awake()
    {
        Instance = this;
        if (outOfBounds == null) outOfBounds = FindAnyObjectByType<OutOfBounds>();
        if (penaltyRule == null) penaltyRule = FindAnyObjectByType<PenaltyShotRule>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Pranesimai ----------
    public void Report(FoulReport r)
    {
        if (!CanCall) return;
        if (r.offender != null) r.awardedTeam = Other(r.offender.team);
        if (!hasPending || r.priority > pending.priority)
        {
            pending = r;
            hasPending = true;
        }
    }

    public void TurnOver(TeamSide awardedTeam, Vector2 spot, string text)
    {
        Report(new FoulReport { awardedTeam = awardedTeam, spot = spot, text = text, priority = 0 });
    }

    void LateUpdate()
    {
        if (!hasPending) return;
        hasPending = false;
        if (!CanCall || outOfBounds == null) return;
        Resolve(pending);
    }

    // ---------- Sprendimas ----------
    void Resolve(FoulReport r)
    {
        CardType card = CardType.None;
        if (r.card && r.offender != null) card = AddFoul(r.offender);

        Referee near = Referee.Nearest(r.spot);
        string text = r.text;

        if (card != CardType.None)
        {
            if (near != null) near.Signal(Trigger(card));
            text += "\n" + CardText(card);
        }
        else if (near != null) near.Signal(r.penalty ? "Penalty" : "FreeThrow");

        if (r.penalty)
            foreach (Referee other in Referee.All)
                if (other != near) other.Signal("Penalty");

        if (card != CardType.None) CardGiven?.Invoke(r.offender, card);

        if (r.penalty && penaltyRule != null && r.victim != null) penaltyRule.Begin(r.victim, text);
        else outOfBounds.AwardFreeThrow(r.awardedTeam, r.spot, text);
    }

    CardType AddFoul(BallHandler offender)
    {
        foulCount.TryGetValue(offender, out int n);
        n++;
        foulCount[offender] = n;
        return n == 1 ? CardType.Warning : n == 2 ? CardType.Yellow : CardType.Red;
    }

    string Trigger(CardType card)
    {
        return card == CardType.Warning ? "Warning" : card == CardType.Yellow ? "YellowCard" : "RedCard";
    }

    string CardText(CardType card)
    {
        return card == CardType.Warning ? warningText : card == CardType.Yellow ? yellowText : redText;
    }

    public int FoulsOf(BallHandler h)
    {
        return h != null && foulCount.TryGetValue(h, out int n) ? n : 0;
    }

    // ---------- Stumimo tikrinimas ----------
    public static float contactDistance = 0.2f;

    public static bool IsPushing(BallHandler pusher, BallHandler victim, float minAlign)
    {
        KayakController k = pusher.GetComponent<KayakController>();
        if (k == null || k.ForwardInput <= 0f) return false;

        Vector2 forward = -pusher.transform.up;
        Vector2 toVictim = ((Vector2)victim.transform.position - (Vector2)pusher.transform.position).normalized;
        if (Vector2.Dot(forward, toVictim) < minAlign) return false;

        pusher.GetComponents(collidersA);
        victim.GetComponents(collidersB);
        foreach (Collider2D a in collidersA)
        {
            if (a == null || !a.enabled || a.isTrigger) continue;
            foreach (Collider2D b in collidersB)
            {
                if (b == null || !b.enabled || b.isTrigger) continue;
                if (Physics2D.Distance(a, b).distance <= contactDistance) return true;
            }
        }
        return false;
    }

    public static TeamSide Other(TeamSide t)
    {
        return t == TeamSide.A ? TeamSide.B : TeamSide.A;
    }
}