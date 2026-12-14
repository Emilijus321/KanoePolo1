using UnityEngine;
public class ScoreManager : MonoBehaviour
{
    public string teamAName = "Team A";
    public string teamBName = "Team B";

    public int ScoreA { get; private set; }
    public int ScoreB { get; private set; }

    public void AddGoal(Goal goal)
    {
        if (goal.defendingTeam == TeamSide.A) ScoreB++;
        else ScoreA++;

        Debug.Log("Rezultatas: " + ScoreLine());
    }

    public string ScoreLine()
    {
        return teamAName + "  " + ScoreA + " : " + ScoreB + "  " + teamBName;
    }
}