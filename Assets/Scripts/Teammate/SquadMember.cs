using UnityEngine;

public class SquadMember : MonoBehaviour
{
    public bool OnBench { get; private set; }
    public bool IsLeaving { get; private set; }

    public KayakController Kayak { get { Cache(); return kayak; } }
    public PlayerAI AI { get { Cache(); return ai; } }
    public BallHandler Handler { get { Cache(); return handler; } }
    public Fatigue Fatigue { get { Cache(); return fatigue; } }

    BallHandler handler;
    PlayerAI ai;
    KayakController kayak;
    CapsizeController capsize;
    PaddleBlock block;
    Goalkeeper keeper;
    KayakSounds sounds;
    WakeTrail wake;
    Fatigue fatigue;
    Animator animator;
    Rigidbody2D rb;
    Collider2D[] colliders;
    StaminaBar bar;
    bool cached;

    void Cache()
    {
        if (cached) return;
        cached = true;
        handler = GetComponent<BallHandler>();
        ai = GetComponent<PlayerAI>();
        kayak = GetComponent<KayakController>();
        capsize = GetComponent<CapsizeController>();
        block = GetComponent<PaddleBlock>();
        keeper = GetComponent<Goalkeeper>();
        sounds = GetComponent<KayakSounds>();
        wake = GetComponent<WakeTrail>();
        fatigue = GetComponent<Fatigue>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        colliders = GetComponents<Collider2D>();
        bar = GetComponentInChildren<StaminaBar>(true);
    }

    // ---------- Busenos ----------

    public void SetBenched(bool benched)
    {
        Cache();
        OnBench = benched;
        IsLeaving = false;

        if (benched)
        {
            StopControl();
            SetPaddling(false);
        }

        SetEnabled(handler, !benched);
        SetEnabled(ai, !benched);
        SetEnabled(kayak, !benched);
        SetEnabled(capsize, !benched);
        SetEnabled(block, !benched);
        SetEnabled(keeper, !benched);
        SetEnabled(sounds, !benched);
        SetEnabled(wake, !benched);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.simulated = !benched;
        }
        foreach (Collider2D c in colliders) c.enabled = !benched;

        if (bar != null) bar.gameObject.SetActive(!benched);
        if (fatigue != null) fatigue.OnBench = benched;
    }

    public void SetLeaving()
    {
        Cache();
        OnBench = false;
        IsLeaving = true;

        StopControl();

        SetEnabled(handler, false);
        SetEnabled(ai, false);
        SetEnabled(capsize, false);
        SetEnabled(block, false);
        SetEnabled(keeper, false);
        SetEnabled(kayak, true);
        SetEnabled(sounds, true);
        SetEnabled(wake, true);

        if (rb != null) rb.simulated = true;
        foreach (Collider2D c in colliders) c.enabled = false;

        if (bar != null) bar.gameObject.SetActive(false);
        if (fatigue != null) fatigue.OnBench = false;
        SetPaddling(true);
    }

    void StopControl()
    {
        if (ai != null) ai.SetActive(false);
        if (handler != null) handler.playerControlled = false;
        if (kayak != null)
        {
            kayak.playerControlled = false;
            kayak.SetAIInput(0f, 0f);
            kayak.SetAISprint(false);
        }
    }

    public void SetPaddling(bool on)
    {
        Cache();
        if (animator == null) return;
        animator.SetBool("IsPaddling", on);
        animator.speed = 1f;
    }

    public void PlaceAt(Vector2 position, float angle)
    {
        Cache();
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
        if (rb != null)
        {
            rb.position = position;
            rb.rotation = angle;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
    }

    static void SetEnabled(Behaviour b, bool on)
    {
        if (b != null) b.enabled = on;
    }
}