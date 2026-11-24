using UnityEngine;
public class ScoreManager : MonoBehaviour
{
    public string teamAName = "Komanda A";
    public string teamBName = "Komanda B";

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