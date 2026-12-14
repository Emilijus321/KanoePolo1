using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class Exclusions : MonoBehaviour
{
    // ---------- Laikai ----------
    [Header("Laikai")]
    public float yellowTime = 120f;
    public float redSubAfter = 120f;

    // ---------- Taisykles ----------
    [Header("Taisykles")]
    public bool returnOnGoal = true;
    public int maxExcluded = 3;
    public string forfeitText = "MATCH OVER\n{0}: 3 players excluded";

    // ---------- Vietos ----------
    [Header("Pasalintuju vietos (x - uz galines linijos, y - i sona nuo vartu centro)")]
    public Vector2[] spots =
    {
        new Vector2(2.5f, -5.5f),
        new Vector2(2.5f, -8f),
        new Vector2(4.5f, -5.5f),
        new Vector2(4.5f, -8f)
    };
    public float enterForward = 1.5f;

    // ---------- Isplaukimas ----------
    [Header("Isplaukimas is aiksteles")]
    public float arriveDistance = 1.5f;
    public float steerAngle = 30f;
    public float leaveTimeout = 15f;

    // ---------- Ekranas ----------
    [Header("Ekranas")]
    public HUDController hud;
    public ScoreManager score;
    public TMP_Text teamAText;
    public TMP_Text teamBText;
    public GameObject teamABox;
    public GameObject teamBBox;
    public string timeColor = "#FFFFFF";
    public string yellowColor = "#FFD24A";
    public string redColor = "#FF4A4A";
    public string returnText = "{0} returns to the field";
    public string subText = "Substitute comes in for {0}";

    class Entry
    {
        public SquadMember member;
        public Squad squad;
        public TeamSide team;
        public bool red;
        public float timeLeft;
        public bool done;
        public bool started;
        public bool arrived;
        public float leftAt;
    }

    readonly List<Entry> entries = new List<Entry>();
    readonly StringBuilder sb = new StringBuilder();
    Squad[] squads;

    float Scale => 1f;

    void Awake()
    {
        squads = FindObjectsByType<Squad>(FindObjectsSortMode.None);
        if (hud == null) hud = FindAnyObjectByType<HUDController>();
        if (score == null) score = FindAnyObjectByType<ScoreManager>();
    }

    void OnEnable()
    {
        FoulManager.CardGiven += OnCard;
        Ball.GoalScored += OnGoalScored;
    }

    void OnDisable()
    {
        FoulManager.CardGiven -= OnCard;
        Ball.GoalScored -= OnGoalScored;
    }

    // ---------- Ivykiai ----------
    void OnCard(BallHandler h, CardType card)
    {
        if (card == CardType.Yellow || card == CardType.Red)
            StartCoroutine(ExcludeNextFrame(h, card == CardType.Red));
    }

    IEnumerator ExcludeNextFrame(BallHandler h, bool red)
    {
        yield return null;
        Exclude(h, red);
    }

    void OnGoalScored(Goal goal)
    {
        if (!returnOnGoal) return;
        if (GameManager.Instance != null && GameManager.Instance.State != MatchState.Playing) return;

        Entry best = null;
        foreach (Entry e in entries)
        {
            if (e.done || e.team != goal.defendingTeam) continue;
            if (best == null || e.timeLeft < best.timeLeft) best = e;
        }
        if (best == null) return;

        if (best.red) SubForRed(best);
        else
        {
            int i = entries.IndexOf(best);
            Return(best, i);
            entries.RemoveAt(i);
        }
    }

    // ---------- Pasalinimas ----------
    void Exclude(BallHandler h, bool red)
    {
        if (h == null) return;
        SquadMember m = h.GetComponent<SquadMember>();
        if (m == null) return;

        Entry existing = entries.Find(x => x.member == m);
        if (existing != null)
        {
            if (red && !existing.red)
            {
                existing.red = true;
                existing.timeLeft = redSubAfter * Scale;
            }
            return;
        }

        Squad s = SquadOf(h.team);
        if (s != null && s.switcher != null && s.switcher.Current == h) s.switcher.Next();

        m.SetLeaving();

        entries.Add(new Entry
        {
            member = m,
            squad = s,
            team = h.team,
            red = red,
            timeLeft = (red ? redSubAfter : yellowTime) * Scale,
            leftAt = Time.time
        });

        if (CountActive(h.team) >= maxExcluded && GameManager.Instance != null)
            GameManager.Instance.ForfeitMatch(string.Format(forfeitText, TeamName(h.team)), h.team);
    }

    void Update()
    {
        bool playing = GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing;
        bool running = GameManager.Instance == null || GameManager.Instance.ClockRunning;
        bool restartPending = OutOfBounds.SetPieceActive || PenaltyShotRule.Active || GoalRestart.Active;

        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry e = entries[i];
            if (e.member == null) continue;

            if (!e.arrived) UpdateLeaving(e, i, playing);

            if (e.done || !running) continue;

            if (!e.started)
            {
                if (restartPending) continue;
                e.started = true;
            }

            e.timeLeft -= Time.deltaTime * GameSettings.ClockSpeed;
            if (e.timeLeft > 0f) continue;

            if (e.red) SubForRed(e);
            else
            {
                Return(e, i);
                entries.RemoveAt(i);
            }
        }

        UpdateText(teamAText, teamABox, TeamSide.A);
        UpdateText(teamBText, teamBBox, TeamSide.B);
    }

    void LateUpdate()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            Entry e = entries[i];
            if (!e.arrived || e.squad == null || e.member == null) continue;
            Goal goal = e.squad.OwnGoal();
            if (goal == null) continue;
            e.member.PlaceAt(Spot(goal, i), e.squad.BenchAngle(goal));
        }
    }

    // ---------- Isplaukimas ----------
    void UpdateLeaving(Entry e, int index, bool playing)
    {
        Goal goal = e.squad != null ? e.squad.OwnGoal() : null;
        if (goal == null || !playing || PauseMenu.IsPaused && !playing)
        {
            Arrive(e);
            return;
        }
        if (PauseMenu.IsPaused) return;

        Vector2 target = Spot(goal, index);
        Vector2 pos = e.member.transform.position;

        if (Vector2.Distance(pos, target) <= arriveDistance || Time.time - e.leftAt > leaveTimeout)
        {
            Arrive(e);
            return;
        }

        Vector2 forward = -e.member.transform.up;
        float angle = Vector2.SignedAngle(forward, target - pos);
        float turn = Mathf.Clamp(angle / steerAngle, -1f, 1f);
        float forwardInput = Mathf.Abs(angle) < 60f ? 1f : 0.3f;
        if (e.member.Kayak != null) e.member.Kayak.SetAIInput(forwardInput, turn);
    }

    void Arrive(Entry e)
    {
        e.arrived = true;
        e.member.SetBenched(true);
        if (e.member.Fatigue != null) e.member.Fatigue.OnBench = false;
    }

    void SubForRed(Entry e)
    {
        e.done = true;
        if (e.squad != null && e.squad.ReplaceSentOff(e.member) && hud != null)
            hud.ShowMessage(string.Format(subText, DisplayName(e.member)), 1.5f);
    }

    void Return(Entry e, int index)
    {
        Goal goal = e.squad != null ? e.squad.OwnGoal() : null;
        bool wasArrived = e.arrived;
        e.member.SetBenched(false);

        if (goal != null && wasArrived)
        {
            Vector2 toField = new Vector2(-Mathf.Sign(goal.transform.position.x), 0f);
            e.member.PlaceAt(Spot(goal, index) + toField * enterForward, e.squad.BenchAngle(goal));
        }

        if (hud != null) hud.ShowMessage(string.Format(returnText, DisplayName(e.member)), 1.5f);
    }

    // ---------- Ekranas ----------
    void UpdateText(TMP_Text text, GameObject box, TeamSide team)
    {
        if (text == null) return;

        sb.Clear();
        foreach (Entry e in entries)
        {
            if (e.done || e.team != team || e.member == null) continue;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append("<color=").Append(e.red ? redColor : yellowColor).Append('>');
            sb.Append(DisplayName(e.member)).Append("</color>  ");
            sb.Append("<color=").Append(timeColor).Append('>');
            sb.Append(FormatTime(e.timeLeft)).Append("</color>");
        }

        bool show = sb.Length > 0;
        text.text = sb.ToString();
        text.enabled = show;
        if (box != null && box.activeSelf != show) box.SetActive(show);
    }

    static string FormatTime(float seconds)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    // ---------- Pagalbiniai ----------
    static string DisplayName(SquadMember m)
    {
        string n = m.name;
        int i = n.Length;
        while (i > 0 && char.IsDigit(n[i - 1])) i--;
        return i < n.Length ? "#" + n.Substring(i) : n;
    }

    int CountActive(TeamSide team)
    {
        int n = 0;
        foreach (Entry e in entries) if (!e.done && e.team == team) n++;
        return n;
    }

    string TeamName(TeamSide team)
    {
        if (score == null) return team == TeamSide.A ? "Team A" : "Team B";
        return team == TeamSide.A ? score.teamAName : score.teamBName;
    }

    Vector2 Spot(Goal goal, int i)
    {
        Vector2 g = goal.transform.position;
        float outward = Mathf.Sign(g.x);
        Vector2 o = spots != null && spots.Length > 0 ? spots[i % spots.Length] : new Vector2(2.5f, -5.5f);
        return new Vector2(g.x + outward * o.x, g.y + o.y);
    }

    Squad SquadOf(TeamSide t)
    {
        if (squads == null) return null;
        foreach (Squad s in squads) if (s != null && s.team == t) return s;
        return null;
    }
}