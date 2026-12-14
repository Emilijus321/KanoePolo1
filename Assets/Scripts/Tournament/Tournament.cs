using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class Tournament
{
    public const int GroupCount = 6;
    public const int PotSize = 6;
    const string FileName = "tournament.json";

    static readonly string[] Round1Names = { "A", "B", "C", "D", "E", "F" };
    static readonly string[] Round2Names = { "G", "H", "I", "J" };
    static readonly string[,] Round2Seeds =
    {
        { "A1", "E1", "C2" },
        { "B1", "F1", "D2" },
        { "C1", "A2", "F2" },
        { "D1", "B2", "E2" }
    };

    public static TournamentState Current { get; private set; }
    public static event Action Changed;

    static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave => File.Exists(SavePath);
    public static string UserCode => Current != null ? Current.userCode : null;
    public static MatchRecord ActiveMatch => Current != null && Current.activeMatchId >= 0 ? GetMatch(Current.activeMatchId) : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Current = null;
        Changed = null;
    }

    // ---------- Issaugojimas ----------
    public static bool Load()
    {
        if (!HasSave) return false;
        try
        {
            Current = JsonUtility.FromJson<TournamentState>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Tournament load failed: " + e.Message);
            Current = null;
        }
        return Current != null;
    }

    public static void Save()
    {
        if (Current == null) return;
        File.WriteAllText(SavePath, JsonUtility.ToJson(Current, true));
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(SavePath);
        Current = null;
        Changed?.Invoke();
    }

    // ---------- Naujas turnyras ----------
    public static void StartNew(string userCode)
    {
        Current = new TournamentState { userCode = userCode, stage = TournamentStage.Round1, activeMatchId = -1 };
        DrawGroups();
        foreach (GroupData g in Current.round1) AddRoundRobin(g, 1, TournamentStage.Round1);
        Save();
        Changed?.Invoke();
    }

    static void DrawGroups()
    {
        List<Country> sorted = new List<Country>(Countries.All);
        sorted.Sort((a, b) => b.rating.CompareTo(a.rating));

        for (int g = 0; g < GroupCount; g++) Current.round1.Add(new GroupData { name = Round1Names[g] });

        int pots = sorted.Count / PotSize;
        for (int p = 0; p < pots; p++)
        {
            List<Country> pot = sorted.GetRange(p * PotSize, PotSize);
            Shuffle(pot);
            for (int i = 0; i < pot.Count; i++)
            {
                Current.round1[i].teams.Add(pot[i].code);
                Current.draw.Add(new DrawStep { code = pot[i].code, group = i, pot = p });
            }
        }
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // ---------- Tvarkarastis ----------
    static void AddRoundRobin(GroupData g, int firstRound, TournamentStage stage)
    {
        int[][][] rounds = g.teams.Count == 4
            ? new[] { new[] { new[] { 0, 1 }, new[] { 2, 3 } }, new[] { new[] { 0, 2 }, new[] { 1, 3 } }, new[] { new[] { 0, 3 }, new[] { 1, 2 } } }
            : new[] { new[] { new[] { 0, 1 } }, new[] { new[] { 0, 2 } }, new[] { new[] { 1, 2 } } };

        for (int r = 0; r < rounds.Length; r++)
            foreach (int[] pair in rounds[r])
                AddMatch(stage, firstRound + r, g.name, g.name + (r + 1), g.teams[pair[0]], g.teams[pair[1]], false);
    }

    static MatchRecord AddMatch(TournamentStage stage, int round, string group, string label, string home, string away, bool knockout)
    {
        MatchRecord m = new MatchRecord
        {
            id = Current.matches.Count,
            stage = stage,
            round = round,
            group = group,
            label = label,
            home = home,
            away = away,
            knockout = knockout
        };
        Current.matches.Add(m);
        return m;
    }

    public static MatchRecord GetMatch(int id)
    {
        return Current != null && id >= 0 && id < Current.matches.Count ? Current.matches[id] : null;
    }

    public static MatchRecord FindMatch(string label)
    {
        if (Current == null) return null;
        foreach (MatchRecord m in Current.matches) if (m.label == label) return m;
        return null;
    }

    // ---------- Vartotojo rungtynes ----------
    public static MatchRecord NextUserMatch()
    {
        if (Current == null) return null;
        MatchRecord best = null;
        foreach (MatchRecord m in Current.matches)
        {
            if (m.played || !m.Involves(Current.userCode)) continue;
            if (best == null || m.round < best.round) best = m;
        }
        return best;
    }

    public static MatchRecord BeginNextUserMatch()
    {
        MatchRecord m = NextUserMatch();
        if (m == null) return null;

        foreach (MatchRecord other in Current.matches)
            if (!other.played && other.round < m.round && !other.Involves(Current.userCode))
                MatchSimulator.Play(other);

        Current.activeMatchId = m.id;
        Save();
        Changed?.Invoke();
        return m;
    }

    public static void ReportUserResult(int homeGoals, int awayGoals, bool overtime = false)
    {
        MatchRecord m = ActiveMatch;
        if (m == null) return;

        m.homeGoals = homeGoals;
        m.awayGoals = awayGoals;
        m.overtime = overtime;
        if (m.knockout && homeGoals == awayGoals) MatchSimulator.ResolveOvertime(m);
        m.played = true;
        Current.activeMatchId = -1;

        foreach (MatchRecord other in Current.matches)
            if (!other.played && other.round <= m.round && !other.Involves(Current.userCode))
                MatchSimulator.Play(other);

        Advance();
        Save();
        Changed?.Invoke();
    }

    public static void SimulateToEnd(bool includeUser)
    {
        if (Current == null) return;
        int guard = 0;
        while (Current.stage != TournamentStage.Finished && guard++ < 20)
        {
            foreach (MatchRecord m in Current.matches)
                if (!m.played && (includeUser || !m.Involves(Current.userCode)))
                    MatchSimulator.Play(m);
            if (!Advance()) break;
        }
        Current.activeMatchId = -1;
        Save();
        Changed?.Invoke();
    }

    // ---------- Etapai ----------
    static bool Advance()
    {
        bool changed = false;
        while (Current.stage != TournamentStage.Finished && StageComplete(Current.stage))
        {
            BuildNext();
            changed = true;
        }
        return changed;
    }

    static bool StageComplete(TournamentStage stage)
    {
        bool any = false;
        foreach (MatchRecord m in Current.matches)
        {
            if (m.stage != stage) continue;
            any = true;
            if (!m.played) return false;
        }
        return any;
    }

    static void BuildNext()
    {
        switch (Current.stage)
        {
            case TournamentStage.Round1: BuildRound2(); break;
            case TournamentStage.Round2: BuildQuarterfinals(); break;
            case TournamentStage.Quarterfinals: BuildSemifinals(); break;
            case TournamentStage.Semifinals: BuildFinals(); break;
            case TournamentStage.Finals: BuildFinalRanking(); break;
        }
    }

    static void BuildRound2()
    {
        for (int g = 0; g < Round2Names.Length; g++)
        {
            GroupData group = new GroupData { name = Round2Names[g] };
            for (int s = 0; s < 3; s++) group.teams.Add(Seed(Round2Seeds[g, s]));
            Current.round2.Add(group);
            AddRoundRobin(group, 4, TournamentStage.Round2);
        }
        Current.stage = TournamentStage.Round2;
    }

    static string Seed(string seed)
    {
        GroupData g = GetGroup(seed.Substring(0, 1));
        int place = int.Parse(seed.Substring(1));
        return Standings(g)[place - 1].code;
    }

    static void BuildQuarterfinals()
    {
        AddMatch(TournamentStage.Quarterfinals, 7, "", "QF1", Seed("G1"), Seed("H2"), true);
        AddMatch(TournamentStage.Quarterfinals, 7, "", "QF2", Seed("H1"), Seed("G2"), true);
        AddMatch(TournamentStage.Quarterfinals, 7, "", "QF3", Seed("I1"), Seed("J2"), true);
        AddMatch(TournamentStage.Quarterfinals, 7, "", "QF4", Seed("J1"), Seed("I2"), true);
        Current.stage = TournamentStage.Quarterfinals;
    }

    static void BuildSemifinals()
    {
        AddMatch(TournamentStage.Semifinals, 8, "", "SF1", FindMatch("QF1").Winner, FindMatch("QF3").Winner, true);
        AddMatch(TournamentStage.Semifinals, 8, "", "SF2", FindMatch("QF2").Winner, FindMatch("QF4").Winner, true);
        AddMatch(TournamentStage.Semifinals, 8, "", "PS1", FindMatch("QF1").Loser, FindMatch("QF3").Loser, true);
        AddMatch(TournamentStage.Semifinals, 8, "", "PS2", FindMatch("QF2").Loser, FindMatch("QF4").Loser, true);
        Current.stage = TournamentStage.Semifinals;
    }

    static void BuildFinals()
    {
        AddMatch(TournamentStage.Finals, 9, "", "P7", FindMatch("PS1").Loser, FindMatch("PS2").Loser, true);
        AddMatch(TournamentStage.Finals, 9, "", "P5", FindMatch("PS1").Winner, FindMatch("PS2").Winner, true);
        AddMatch(TournamentStage.Finals, 9, "", "BRONZE", FindMatch("SF1").Loser, FindMatch("SF2").Loser, true);
        AddMatch(TournamentStage.Finals, 9, "", "FINAL", FindMatch("SF1").Winner, FindMatch("SF2").Winner, true);
        Current.stage = TournamentStage.Finals;
    }

    static void BuildFinalRanking()
    {
        List<string> r = Current.finalRanking;
        r.Clear();
        r.Add(FindMatch("FINAL").Winner);
        r.Add(FindMatch("FINAL").Loser);
        r.Add(FindMatch("BRONZE").Winner);
        r.Add(FindMatch("BRONZE").Loser);
        r.Add(FindMatch("P5").Winner);
        r.Add(FindMatch("P5").Loser);
        r.Add(FindMatch("P7").Winner);
        r.Add(FindMatch("P7").Loser);
        r.AddRange(RankPlace(Current.round2, 2));
        r.AddRange(RankPlace(Current.round1, 2));
        r.AddRange(RankPlace(Current.round1, 3));
        Current.stage = TournamentStage.Finished;
    }

    static List<string> RankPlace(List<GroupData> groups, int index)
    {
        List<StandingRow> rows = new List<StandingRow>();
        foreach (GroupData g in groups)
        {
            List<StandingRow> s = Standings(g);
            if (index < s.Count) rows.Add(s[index]);
        }
        rows.Sort(CompareRows);
        List<string> codes = new List<string>();
        foreach (StandingRow row in rows) codes.Add(row.code);
        return codes;
    }

    public static int FinalPlace(string code)
    {
        if (Current == null) return -1;
        int i = Current.finalRanking.IndexOf(code);
        return i >= 0 ? i + 1 : -1;
    }

    // ---------- Lenteles ----------
    public static GroupData GetGroup(string name)
    {
        if (Current == null) return null;
        foreach (GroupData g in Current.round1) if (g.name == name) return g;
        foreach (GroupData g in Current.round2) if (g.name == name) return g;
        return null;
    }

    public static List<StandingRow> Standings(GroupData g)
    {
        List<StandingRow> rows = BuildRows(g.teams, g.name, null);
        rows.Sort((a, b) => b.points.CompareTo(a.points));

        int i = 0;
        while (i < rows.Count)
        {
            int j = i + 1;
            while (j < rows.Count && rows[j].points == rows[i].points) j++;

            if (j - i > 1)
            {
                List<string> tied = new List<string>();
                for (int k = i; k < j; k++) tied.Add(rows[k].code);
                List<StandingRow> mini = BuildRows(tied, g.name, tied);
                List<StandingRow> part = rows.GetRange(i, j - i);
                part.Sort((a, b) =>
                {
                    StandingRow ma = mini.Find(x => x.code == a.code);
                    StandingRow mb = mini.Find(x => x.code == b.code);
                    if (ma.points != mb.points) return mb.points.CompareTo(ma.points);
                    if (ma.GoalDiff != mb.GoalDiff) return mb.GoalDiff.CompareTo(ma.GoalDiff);
                    return CompareRows(a, b);
                });
                for (int k = 0; k < part.Count; k++) rows[i + k] = part[k];
            }
            i = j;
        }
        return rows;
    }

    static List<StandingRow> BuildRows(List<string> teams, string group, List<string> only)
    {
        List<StandingRow> rows = new List<StandingRow>();
        foreach (string t in teams) rows.Add(new StandingRow { code = t });

        foreach (MatchRecord m in Current.matches)
        {
            if (!m.played || m.group != group) continue;
            if (only != null && (!only.Contains(m.home) || !only.Contains(m.away))) continue;

            StandingRow h = rows.Find(r => r.code == m.home);
            StandingRow a = rows.Find(r => r.code == m.away);
            if (h == null || a == null) continue;

            Apply(h, m.homeGoals, m.awayGoals);
            Apply(a, m.awayGoals, m.homeGoals);
        }
        return rows;
    }

    static void Apply(StandingRow r, int scored, int conceded)
    {
        r.played++;
        r.goalsFor += scored;
        r.goalsAgainst += conceded;
        if (scored > conceded) { r.won++; r.points += 3; }
        else if (scored == conceded) { r.drawn++; r.points += 1; }
        else r.lost++;
    }

    static int CompareRows(StandingRow a, StandingRow b)
    {
        if (a.points != b.points) return b.points.CompareTo(a.points);
        if (a.GoalDiff != b.GoalDiff) return b.GoalDiff.CompareTo(a.GoalDiff);
        if (a.goalsFor != b.goalsFor) return b.goalsFor.CompareTo(a.goalsFor);
        return Countries.Rating(b.code).CompareTo(Countries.Rating(a.code));
    }
}
