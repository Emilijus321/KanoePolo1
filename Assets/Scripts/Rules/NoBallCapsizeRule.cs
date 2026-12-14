using UnityEngine;

public class NoBallCapsizeRule : MonoBehaviour
{
    // ---------- Taisykle ----------
    [Header("Taisykle")]
    public int priority = 2;
    public string text = "Capsized a player without the ball!";

    void OnEnable() { CapsizeController.Capsized += OnCapsized; }
    void OnDisable() { CapsizeController.Capsized -= OnCapsized; }

    void OnCapsized(CapsizeController pusher, CapsizeController target, CapsizeInfo info)
    {
        if (info.targetHadBall || FoulManager.Instance == null) return;

        FoulManager.Instance.Report(new FoulReport
        {
            offender = pusher.Handler,
            victim = target.Handler,
            spot = target.transform.position,
            text = text,
            card = true,
            priority = priority
        });
    }
}
