using UnityEngine;

public class IllegalCapsizeRule : MonoBehaviour
{
    // ---------- Taisykle ----------
    [Header("Taisykle")]
    public float checkDistance = 1f;
    public float kayakHalfLength = 1.7f;
    public float hitRadius = 0.7f;
    public int priority = 3;
    public string text = "Capsized onto another kayak!";

    void OnEnable() { CapsizeController.Capsized += OnCapsized; }
    void OnDisable() { CapsizeController.Capsized -= OnCapsized; }

    void OnCapsized(CapsizeController pusher, CapsizeController target, CapsizeInfo info)
    {
        if (FoulManager.Instance == null) return;

        Vector2 point = (Vector2)target.transform.position + info.fallDirection * checkDistance;

        foreach (BallHandler h in BallHandler.All)
        {
            if (h == null || !h.isActiveAndEnabled || h == target.Handler || h == pusher.Handler) continue;

            Vector2 c = h.transform.position;
            Vector2 f = -h.transform.up;
            if (DistanceToSegment(point, c - f * kayakHalfLength, c + f * kayakHalfLength) > hitRadius) continue;

            FoulManager.Instance.Report(new FoulReport
            {
                offender = pusher.Handler,
                victim = target.Handler,
                spot = target.transform.position,
                text = text,
                card = true,
                priority = priority
            });
            return;
        }
    }

    static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
        return Vector2.Distance(p, a + ab * t);
    }
}