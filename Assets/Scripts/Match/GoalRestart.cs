using System.Collections;
using UnityEngine;
public class GoalRestart : MonoBehaviour
{
    public static bool Active { get; private set; }  

    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;

    [Header("Garsas")]
    public AudioSource audioSource;
    public AudioClip whistleClip;

    [Header("Atnaujinimas")]
    public float centerRadius = 3.5f;     
    public float lineZone = 0.75f;             
    public float maxLineupWait = 0f;      

    [Header("AI issirikiavimas ant vidurio linijos")]
    public float lineOffset = 0f;         
    public float spacing = 3f;            

    public TeamSide RestartTeam { get; private set; }

    static readonly float[] slotOffsets = { 0f, -1f, 1f, -2f, 2f };

    void Awake()
    {
        Active = false;
        if (ball == null) ball = FindFirstObjectByType<Ball>();
    }

    void OnEnable() { Ball.GoalScored += OnGoalScored; }

    void OnDisable()
    {
        Ball.GoalScored -= OnGoalScored;
        Active = false;
    }

    void OnGoalScored(Goal goal)
    {
        if (Active || ball == null) return;
        StartCoroutine(Restart(goal.defendingTeam));  
    }

    IEnumerator Restart(TeamSide conceding)
    {
        Active = true;
        RestartTeam = conceding;
        if (audioSource != null && whistleClip != null) audioSource.PlayOneShot(whistleClip);
        ball.RestrictPickup = true;
        ball.AllowedTeam = conceding;

        float carrierAtCenterSince = -1f;

        while (true)
        {
            if (!Playing()) { End(); yield break; }

            BallHandler carrier = ball.Owner != null && ball.Owner.team == conceding ? ball.Owner : null;
            bool carrierAtCenter = carrier != null &&
                                   Vector2.Distance(carrier.transform.position, Vector2.zero) <= centerRadius;

            if (carrierAtCenter && carrierAtCenterSince < 0f) carrierAtCenterSince = Time.time;
            if (!carrierAtCenter) carrierAtCenterSince = -1f;

            ball.ShowRaised = carrierAtCenter;
    
            bool timeout = maxLineupWait > 0f && carrierAtCenterSince >= 0f &&
                           Time.time - carrierAtCenterSince > maxLineupWait;

            if (carrierAtCenter && (AllAtLine(conceding) || timeout)) break;

            yield return null;
        }

        if (audioSource != null && whistleClip != null) audioSource.PlayOneShot(whistleClip);
        End();
    }

    void End()
    {
        ball.ShowRaised = false;
        ball.RestrictPickup = false;
        Active = false;
    }

    bool AllAtLine(TeamSide t)
    {
        foreach (BallHandler h in BallHandler.All)
        {
            if (h == null || h.team != t || h.HasBall || h.IsCapsized) continue;
            if (Mathf.Abs(h.transform.position.x) > lineZone) return false;  
        }
        return true;
    }

    public Vector2 LineupSpot(TeamSide t, int slot)
    {
        float side = OwnSide(t);
        float offset = slot < slotOffsets.Length ? slotOffsets[slot] : slot;
        return new Vector2(side * lineOffset, offset * spacing);
    }

    public Vector2 LineupFace(TeamSide t, int slot)
    {
        return LineupSpot(t, slot) + new Vector2(-OwnSide(t) * 10f, 0f);
    }

    float OwnSide(TeamSide t)
    {
        foreach (Goal g in Goal.All)
            if (g.defendingTeam == t) return Mathf.Sign(g.transform.position.x);
        return t == TeamSide.A ? -1f : 1f;
    }

    static bool Playing()
    {
        return GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing;
    }
}