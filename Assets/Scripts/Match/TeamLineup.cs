using System.Collections.Generic;
using UnityEngine;
public class TeamLineup : MonoBehaviour
{
    [Header("Komanda")]
    public TeamSide team = TeamSide.A;
    public List<Transform> players = new List<Transform>();
    public Transform goalkeeper;            

    [Header("Isdestymas")]
    public float distanceFromGoal = 3.5f;    
    public float spacing = 4f;             
    public float goalkeeperCloser = 0f;       

    void Start()
    {
        Lineup();
    }

    public void Lineup()
    {
        players.RemoveAll(p => p == null);
        if (players.Count == 0) return;

        Goal ownGoal = FindOwnGoal();
        if (ownGoal == null)
        {
            Debug.LogWarning("TeamLineup: nerasti komandos " + team + " vartai");
            return;
        }

        Vector2 goalPos = ownGoal.transform.position;
        float outward = Mathf.Sign(goalPos.x);       
        float lineX = goalPos.x - outward * distanceFromGoal;
        float facing = outward < 0f ? 90f : -90f;       

        Transform keeper = goalkeeper != null ? goalkeeper : players[0];
        List<Transform> others = new List<Transform>(players);
        others.Remove(keeper);

        int count = players.Count;
        int middle = count / 2;

        List<int> slotOrder = new List<int> { middle };
        for (int d = 1; slotOrder.Count < count; d++)
        {
            if (middle - d >= 0) slotOrder.Add(middle - d);
            if (middle + d < count && slotOrder.Count < count) slotOrder.Add(middle + d);
        }

        for (int k = 0; k < count; k++)
        {
            float y = goalPos.y + (slotOrder[k] - (count - 1) / 2f) * spacing;

            if (k == 0)
                Place(keeper, new Vector2(lineX + outward * goalkeeperCloser, y), facing);
            else
                Place(others[k - 1], new Vector2(lineX, y), facing);
        }
    }

    Goal FindOwnGoal()
    {
        foreach (Goal g in Goal.All)
            if (g.defendingTeam == team) return g;
        return null;
    }

    static void Place(Transform player, Vector2 position, float angle)
    {
        player.position = position;
        player.rotation = Quaternion.Euler(0f, 0f, angle);

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = position;
            rb.rotation = angle;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }
}