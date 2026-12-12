using UnityEngine;

[RequireComponent(typeof(KayakController))]
public class Fatigue : MonoBehaviour
{
    [Header("Pagrindine stamina (skaiciai 10 min kelinio rungtynems)")]
    [Range(0f, 1f)] public float startValue = 1f;
    public float referencePeriodMinutes = 10f;
    public float drainPerSecond = 1f / 1200f;
    public float paddleDrainPerSecond = 1f / 900f;
    public float sprintDrainPerMeter = 1f / 400f;
    public float contactDrainPerSecond = 1f / 300f;
    public float pushCost = 0.02f;
    public float capsizedCost = 0.03f;

    [Header("Atsigavimas uz vartu")]
    public float benchRecoveryTime = 120f;

    [Header("Visiskai pavarges")]
    [Range(0.1f, 1f)] public float spentSpeedFactor = 0.4f;

    public float Main { get; private set; }
    public bool IsSpent => Main <= 0f;
    public bool OnBench { get; set; }
    public float RoleFactor { get; set; } = 1f;
    public float SpeedFactor => IsSpent ? spentSpeedFactor : 1f;

    KayakController kayak;
    CapsizeController capsize;
    Rigidbody2D rb;
    bool wasCapsized;
    float lastContactTime = -10f;

    void Awake()
    {
        kayak = GetComponent<KayakController>();
        capsize = GetComponent<CapsizeController>();
        rb = GetComponent<Rigidbody2D>();
        Main = startValue;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        float scale = MatchScale();

        if (OnBench)
        {
            Main = Mathf.Min(1f, Main + dt * scale / benchRecoveryTime);
            return;
        }

        if (!Playing()) return;

        float drain = drainPerSecond * dt;
        if (kayak.IsPaddlingInput) drain += paddleDrainPerSecond * dt;
        if (kayak.IsSprinting) drain += rb.linearVelocity.magnitude * dt * sprintDrainPerMeter;
        if (Time.time - lastContactTime < 0.15f) drain += contactDrainPerSecond * dt;
        Main = Mathf.Max(0f, Main - drain * scale * RoleFactor);

        bool capsized = capsize != null && capsize.IsCapsized;
        if (capsized && !wasCapsized) Spend(capsizedCost);
        wasCapsized = capsized;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (!kayak.IsPaddlingInput) return;
        if (collision.collider.GetComponentInParent<KayakController>() == null) return;
        lastContactTime = Time.time;
    }

    public void Spend(float amount)
    {
        Main = Mathf.Max(0f, Main - amount * MatchScale());
    }

    float MatchScale()
    {
        if (GameManager.Instance == null) return 1f;
        float periodMinutes = Mathf.Max(0.5f, GameManager.Instance.periodLength / 60f);
        return referencePeriodMinutes / periodMinutes;
    }

    static bool Playing()
    {
        return GameManager.Instance == null || GameManager.Instance.State == MatchState.Playing;
    }
}
