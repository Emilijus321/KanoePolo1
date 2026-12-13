using System.Collections.Generic;
using UnityEngine;

public class Squad : MonoBehaviour
{
    [Header("Komanda")]
    public TeamSide team = TeamSide.A;
    public List<SquadMember> bench = new List<SquadMember>();
    public TeamAI teamAI;
    public PlayerSwitcher switcher;
    public TeamLineup lineup;
    public BallSprint ballSprint;

    [Header("Atsarginiu vietos (x - uz galines linijos, y - i sona nuo vartu centro)")]
    public Vector2[] benchOffsets =
    {
        new Vector2(2.5f, 3f),
        new Vector2(2.5f, 5.5f),
        new Vector2(2.5f, -3f)
    };

    [Header("Keitimai")]
    public bool autoChoose = true;
    public SubstitutionPanel panel;
    public float arriveDistance = 2f;
    public float enterForward = 1.5f;
    public float steerAngle = 30f;

    class Leaver
    {
        public SquadMember member;
        public int benchIndex;
        public bool waiting;
        public bool asked;
    }

    readonly List<Leaver> leavers = new List<Leaver>();
    bool hasPossession;
    TeamSide lastPossession;

    void Awake()
    {
        if (ballSprint == null) ballSprint = FindAnyObjectByType<BallSprint>();
        bench.RemoveAll(m => m == null);
        foreach (SquadMember m in bench) m.SetBenched(true);
    }

    void OnEnable()
    {
        Ball.GoalScored += OnGoal;
        Ball.Caught += OnCaught;
        Ball.BallReset += OnBallReset;
    }

    void OnDisable()
    {
        Ball.GoalScored -= OnGoal;
        Ball.Caught -= OnCaught;
        Ball.BallReset -= OnBallReset;
    }

    void Update()
    {
        if (PauseMenu.IsPaused) return;

        Goal goal = OwnGoal();
        if (goal == null) return;

        for (int i = leavers.Count - 1; i >= 0; i--)
        {
            Leaver l = leavers[i];
            if (l.waiting) continue;

            Vector2 target = BenchSpot(goal, l.benchIndex);
            Vector2 pos = l.member.transform.position;

            if (Vector2.Distance(pos, target) <= arriveDistance)
            {
                if (autoChoose || panel == null)
                {
                    Swap(l, goal, l.benchIndex);
                    leavers.RemoveAt(i);
                }
                else
                {
                    l.waiting = true;
                    l.member.Kayak.SetAIInput(0f, 0f);
                    l.member.SetPaddling(false);
                }
                continue;
            }

            Steer(l.member, target);
        }

        if (panel != null && !panel.IsOpen) AskNext();
    }

    void LateUpdate()
    {
        Goal goal = OwnGoal();
        if (goal == null) return;

        float angle = BenchAngle(goal);
        for (int i = 0; i < bench.Count; i++)
        {
            if (bench[i] == null || !bench[i].OnBench) continue;
            bench[i].PlaceAt(BenchSpot(goal, i), angle);
        }
    }

    // ---------- Ivykiai ----------

    void OnGoal(Goal goal)
    {
        OpenWindow();
    }

    void OnCaught(BallHandler handler)
    {
        bool changed = hasPossession && handler.team != lastPossession;
        hasPossession = true;
        lastPossession = handler.team;
        if (changed) OpenWindow();
    }

    void OnBallReset()
    {
        hasPossession = false;
    }

    // ---------- Keitimas zaidimo metu ----------

    void OpenWindow()
    {
        if (teamAI == null) return;
        if (GameManager.Instance != null && GameManager.Instance.State != MatchState.Playing) return;

        foreach (PlayerAI p in teamAI.players)
        {
            if (p == null || !p.isActiveAndEnabled) continue;

            SquadMember m = p.GetComponent<SquadMember>();
            if (m == null || m.IsLeaving || m.Fatigue == null || !m.Fatigue.IsSpent) continue;
            if (p.Handler.HasBall || p.Handler.IsCapsized || p.IsKeeping) continue;

            int benchIndex = ChooseBench();
            if (benchIndex < 0) return;

            StartLeaving(m, benchIndex);
        }
    }

    int ChooseBench()
    {
        int best = -1;
        float bestMain = -1f;

        for (int i = 0; i < bench.Count; i++)
        {
            if (bench[i] == null || !bench[i].OnBench || Reserved(i)) continue;
            float main = bench[i].Fatigue != null ? bench[i].Fatigue.Main : 1f;
            if (main > bestMain)
            {
                bestMain = main;
                best = i;
            }
        }
        return best;
    }

    SquadMember Freshest()
    {
        SquadMember best = null;
        float bestMain = -1f;
        foreach (SquadMember m in bench)
        {
            if (m == null || !m.OnBench) continue;
            float main = m.Fatigue != null ? m.Fatigue.Main : 1f;
            if (main > bestMain)
            {
                bestMain = main;
                best = m;
            }
        }
        return best;
    }

    bool Reserved(int benchIndex)
    {
        foreach (Leaver l in leavers)
            if (l.benchIndex == benchIndex) return true;
        return false;
    }

    void StartLeaving(SquadMember m, int benchIndex)
    {
        if (switcher != null && switcher.Current == m.Handler) switcher.Next();
        m.SetLeaving();
        leavers.Add(new Leaver { member = m, benchIndex = benchIndex });
    }

    void AskNext()
    {
        Leaver next = null;
        foreach (Leaver l in leavers)
            if (l.waiting && !l.asked) { next = l; break; }
        if (next == null) return;

        next.asked = true;

        List<SquadMember> choices = new List<SquadMember>();
        foreach (SquadMember m in bench)
            if (m != null && m.OnBench) choices.Add(m);

        if (choices.Count == 0) return;

        Leaver waiting = next;
        panel.Show(waiting.member.name, choices, Freshest(), chosen =>
        {
            Goal goal = OwnGoal();
            int index = bench.IndexOf(chosen);
            if (index < 0) index = waiting.benchIndex;
            if (goal != null) Swap(waiting, goal, index);
            leavers.Remove(waiting);
        });
    }

    void Swap(Leaver l, Goal goal, int benchIndex)
    {
        SquadMember outgoing = l.member;
        SquadMember incoming = bench[benchIndex];

        Vector2 spot = BenchSpot(goal, benchIndex);
        Vector2 toField = new Vector2(-Mathf.Sign(goal.transform.position.x), 0f);

        incoming.SetBenched(false);
        incoming.PlaceAt(spot + toField * enterForward, BenchAngle(goal));

        outgoing.SetBenched(true);
        bench[benchIndex] = outgoing;

        ReplaceInLists(outgoing, incoming);
    }

    // ---------- Pertrauka ----------

    public List<SquadMember> FieldMembers()
    {
        List<SquadMember> list = new List<SquadMember>();
        if (teamAI == null) return list;

        foreach (PlayerAI p in teamAI.players)
        {
            if (p == null) continue;
            SquadMember m = p.GetComponent<SquadMember>();
            if (m != null && !m.OnBench && !m.IsLeaving) list.Add(m);
        }
        return list;
    }

    public void SwapNow(SquadMember fieldMember, SquadMember benchMember)
    {
        int index = bench.IndexOf(benchMember);
        if (index < 0 || benchMember == null || fieldMember == null || fieldMember.OnBench) return;

        Vector2 pos = fieldMember.transform.position;
        float angle = fieldMember.transform.eulerAngles.z;

        benchMember.SetBenched(false);
        benchMember.PlaceAt(pos, angle);

        fieldMember.SetBenched(true);
        bench[index] = fieldMember;

        ReplaceInLists(fieldMember, benchMember);
    }

    public void FinishPending()
    {
        if (panel != null && panel.IsOpen) panel.Cancel();

        Goal goal = OwnGoal();
        if (goal != null)
            foreach (Leaver l in leavers) Swap(l, goal, l.benchIndex);
        leavers.Clear();
    }

    public void AutoHalfTimeSubs(float threshold)
    {
        foreach (SquadMember m in FieldMembers())
        {
            if (m.Fatigue == null || m.Fatigue.Main >= threshold) continue;

            SquadMember best = Freshest();
            if (best == null || best.Fatigue == null || best.Fatigue.Main <= m.Fatigue.Main + 0.2f) continue;

            SwapNow(m, best);
        }
    }
    public bool ReplaceSentOff(SquadMember sentOff)
    {
        Goal goal = OwnGoal();
        if (goal == null) return false;

        int index = -1;
        float bestMain = -1f;
        for (int i = 0; i < bench.Count; i++)
        {
            if (bench[i] == null || !bench[i].OnBench || Reserved(i)) continue;
            float main = bench[i].Fatigue != null ? bench[i].Fatigue.Main : 1f;
            if (main > bestMain) { bestMain = main; index = i; }
        }
        if (index < 0) return false;

        SquadMember incoming = bench[index];
        Vector2 toField = new Vector2(-Mathf.Sign(goal.transform.position.x), 0f);
        incoming.SetBenched(false);
        incoming.PlaceAt(BenchSpot(goal, index) + toField * enterForward, BenchAngle(goal));
        bench[index] = null;

        ReplaceInLists(sentOff, incoming);
        return true;
    }
    // ---------- Sarasai ----------

    void ReplaceInLists(SquadMember outgoing, SquadMember incoming)
    {
        if (teamAI != null)
        {
            int i = teamAI.players.IndexOf(outgoing.AI);
            if (i >= 0) teamAI.players[i] = incoming.AI;
        }

        if (switcher != null) switcher.Replace(outgoing.Handler, incoming.Handler);

        if (lineup != null)
        {
            int i = lineup.players.IndexOf(outgoing.transform);
            if (i >= 0) lineup.players[i] = incoming.transform;
            if (lineup.goalkeeper == outgoing.transform) lineup.goalkeeper = incoming.transform;
        }

        if (ballSprint != null)
        {
            RhythmPaddle outPaddle = outgoing.GetComponent<RhythmPaddle>();
            RhythmPaddle inPaddle = incoming.GetComponent<RhythmPaddle>();
            if (inPaddle != null && ballSprint.sprinterA == outPaddle) ballSprint.sprinterA = inPaddle;
            if (inPaddle != null && ballSprint.sprinterB == outPaddle) ballSprint.sprinterB = inPaddle;
        }
    }

    void Steer(SquadMember m, Vector2 target)
    {
        Vector2 pos = m.transform.position;
        Vector2 forward = -m.transform.up;
        float angle = Vector2.SignedAngle(forward, target - pos);
        float turn = Mathf.Clamp(angle / steerAngle, -1f, 1f);
        float forwardInput = Mathf.Abs(angle) < 60f ? 1f : 0.3f;
        m.Kayak.SetAIInput(forwardInput, turn);
    }

    // ---------- Vietos ----------

    public Vector2 BenchSpot(Goal goal, int index)
    {
        Vector2 g = goal.transform.position;
        float outward = Mathf.Sign(g.x);
        Vector2 offset = benchOffsets != null && benchOffsets.Length > 0
            ? benchOffsets[index % benchOffsets.Length]
            : new Vector2(2.5f, 3f);
        return new Vector2(g.x + outward * offset.x, g.y + offset.y);
    }

    public float BenchAngle(Goal goal)
    {
        return Mathf.Sign(goal.transform.position.x) < 0f ? 90f : -90f;
    }

    public Goal OwnGoal()
    {
        foreach (Goal g in Goal.All)
            if (g.defendingTeam == team) return g;
        return null;
    }
}