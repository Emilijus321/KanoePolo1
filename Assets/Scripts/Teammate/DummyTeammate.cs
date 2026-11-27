using UnityEngine;

[RequireComponent(typeof(BallHandler))]
[RequireComponent(typeof(KayakController))]
public class DummyTeammate : MonoBehaviour
{
    public float minHoldTime = 0.8f; 
    public float facingTolerance = 8f;
    public float slowDownAngle = 30f;  
    public bool returnWithLob = false;

    BallHandler handler;
    KayakController kayak;
    float caughtAt = -1f;

    void Awake()
    {
        handler = GetComponent<BallHandler>();
        kayak = GetComponent<KayakController>();
    }

    void Update()
    {
        if (PauseMenu.IsPaused) return;

        if (!handler.HasBall)
        {
            caughtAt = -1f;
            kayak.SetAIInput(0f, 0f);
            return;
        }

        if (caughtAt < 0f) caughtAt = Time.time;

        BallHandler mate = FindClosestTeammate();
        if (mate == null)
        {
            kayak.SetAIInput(0f, 0f);
            return;
        }

        Vector2 forward = -transform.up;
        Vector2 toMate = mate.ReachCenter - handler.ReachCenter;
        float angle = Vector2.SignedAngle(forward, toMate);

        kayak.SetAIInput(0f, Mathf.Clamp(angle / slowDownAngle, -1f, 1f));

        if (Mathf.Abs(angle) <= facingTolerance && Time.time - caughtAt >= minHoldTime)
        {
            kayak.SetAIInput(0f, 0f);
            handler.Pass(returnWithLob);
            caughtAt = -1f;
        }
    }

    BallHandler FindClosestTeammate()
    {
        BallHandler closest = null;
        float bestDistance = float.MaxValue;

        foreach (BallHandler h in BallHandler.All)
        {
            if (h == handler || h.team != handler.team) continue;

            float d = Vector2.Distance(h.ReachCenter, handler.ReachCenter);
            if (d < bestDistance)
            {
                bestDistance = d;
                closest = h;
            }
        }
        return closest;
    }
}