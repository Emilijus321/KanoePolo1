using System.Collections.Generic;
using UnityEngine;

public enum GoalHit { None, Goal, Post, TopBar, BottomBar }
public class Goal : MonoBehaviour
{
    public static readonly List<Goal> All = new List<Goal>();

    public float halfWidth = 0.75f;
    public float minHeight = 2f;
    public float maxHeight = 3f;
    public float frameThickness = 0.15f;
    public TeamSide defendingTeam = TeamSide.A;

    public float HalfWidthWorld => halfWidth * Mathf.Abs(transform.lossyScale.y);

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public GoalHit Check(Vector2 from, Vector2 to, float height, out float crossY)
    {
        crossY = to.y;
        float lineX = transform.position.x;

        if ((from.x - lineX) * (to.x - lineX) > 0f) return GoalHit.None;
        if (Mathf.Approximately(from.x, to.x)) return GoalHit.None;
        if (Mathf.Abs(to.x) < Mathf.Abs(from.x)) return GoalHit.None;

        float t = (lineX - from.x) / (to.x - from.x);
        crossY = Mathf.Lerp(from.y, to.y, t);

        float half = HalfWidthWorld;
        float side = Mathf.Abs(crossY - transform.position.y);
        float ft = frameThickness;

        if (height < minHeight - ft || height > maxHeight + ft) return GoalHit.None;
        if (side > half + ft) return GoalHit.None;

        if (side >= half - ft) return GoalHit.Post;
        if (height <= minHeight + ft) return GoalHit.BottomBar;
        if (height >= maxHeight - ft) return GoalHit.TopBar;

        return GoalHit.Goal;
    }
}