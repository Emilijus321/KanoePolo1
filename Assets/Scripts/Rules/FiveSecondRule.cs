using UnityEngine;

public class FiveSecondRule : MonoBehaviour
{
    // ---------- Nuorodos ----------
    [Header("Nuorodos (jei tuscia - suras pats)")]
    public Ball ball;

    // ---------- Taisykle ----------
    [Header("Taisykle")]
    public float maxHoldTime = 5f;
    public string violationText = "5 SEKUNDES!\nKamuolys priesininkams";

    BallHandler holder;
    float holdSince;

    public float HoldTime => holder != null ? Time.time - holdSince : 0f;

    void Awake()
    {
        if (ball == null) ball = FindAnyObjectByType<Ball>();
    }

    void Update()
    {
        if (ball == null || FoulManager.Instance == null) return;

        BallHandler owner = ball.Owner;
        if (!FoulManager.CanCall || owner == null)
        {
            holder = null;
            return;
        }

        if (owner != holder)
        {
            holder = owner;
            holdSince = Time.time;
            return;
        }

        if (Time.time - holdSince >= maxHoldTime)
        {
            holder = null;
            TeamSide other = owner.team == TeamSide.A ? TeamSide.B : TeamSide.A;
            FoulManager.Instance.TurnOver(other, owner.transform.position, violationText);
        }
    }
}