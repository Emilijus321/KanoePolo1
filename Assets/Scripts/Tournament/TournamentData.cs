using System.Collections.Generic;

public enum TournamentStage { Round1, Round2, Quarterfinals, Semifinals, Finals, Finished }

[System.Serializable]
public class GroupData
{
    public string name;
    public List<string> teams = new List<string>();
}

[System.Serializable]
public class DrawStep
{
    public string code;
    public int group;
    public int pot;
}

[System.Serializable]
public class MatchRecord
{
    public int id;
    public TournamentStage stage;
    public int round;
    public string group;
    public string label;
    public string home;
    public string away;
    public int homeGoals;
    public int awayGoals;
    public bool played;
    public bool overtime;
    public bool knockout;

    public bool Involves(string code) => home == code || away == code;

    public string Winner => !played ? null : homeGoals > awayGoals ? home : awayGoals > homeGoals ? away : null;

    public string Loser => !played ? null : homeGoals > awayGoals ? away : awayGoals > homeGoals ? home : null;
}

[System.Serializable]
public class StandingRow
{
    public string code;
    public int played;
    public int won;
    public int drawn;
    public int lost;
    public int goalsFor;
    public int goalsAgainst;
    public int points;

    public int GoalDiff => goalsFor - goalsAgainst;
}

[System.Serializable]
public class TournamentState
{
    public string userCode;
    public TournamentStage stage;
    public int activeMatchId = -1;
    public List<DrawStep> draw = new List<DrawStep>();
    public List<GroupData> round1 = new List<GroupData>();
    public List<GroupData> round2 = new List<GroupData>();
    public List<MatchRecord> matches = new List<MatchRecord>();
    public List<string> finalRanking = new List<string>();
}