using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class RhythmPaddle : MonoBehaviour
{
    [Header("Ritmas")]
    public float minInterval = 0.16f;     
    public float maxInterval = 0.38f;   
    public float baseImpulse = 2.2f;     
    public float comboBonus = 0.1f;    
    public int maxCombo = 7;
    public float badImpulse = 0.8f;       
    public float steerAngle = 25f;      

    [Header("Kompiuteris")]
    [Range(0f, 1f)] public float aiSkill = 0.6f;           
    public Vector2 aiReaction = new Vector2(0.15f, 0.45f);    

    public bool Active { get; private set; }
    public int Combo { get; private set; }
    public string LastFeedback { get; private set; } = "";

    Rigidbody2D rb;
    KayakController kayak;
    Transform target;
    bool isAI;
    int lastSide;
    float lastStrokeTime = -10f;
    float frozenUntil;
    float aiNextStroke;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        kayak = GetComponent<KayakController>();
    }

    public void Begin(Transform followTarget, bool ai, float freezeTime)
    {
        target = followTarget;
        isAI = ai;
        Active = true;
        Combo = 0;
        lastSide = 0;
        lastStrokeTime = -10f;
        LastFeedback = "";
        frozenUntil = Time.time + freezeTime;
        aiNextStroke = frozenUntil + Random.Range(aiReaction.x, aiReaction.y);
    }

    public void End()
    {
        Active = false;
        if (kayak != null) kayak.SetAIInput(0f, 0f);
        SetPaddlingAnim(false);
    }

    void Update()
    {
        if (!Active || PauseMenu.IsPaused) return;

        Steer();
        SetPaddlingAnim(Time.time - lastStrokeTime < 0.4f);

        if (Time.time < frozenUntil) return; 

        if (isAI)
        {
            if (Time.time >= aiNextStroke) AIStroke();
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.aKey.wasPressedThisFrame) Stroke(-1);
        else if (kb.dKey.wasPressedThisFrame) Stroke(1);
    }

    void Steer()
    {
        if (kayak == null || target == null) return;
        Vector2 forward = -transform.up;
        Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
        float angle = Vector2.SignedAngle(forward, toTarget);
        kayak.SetAIInput(0f, Mathf.Clamp(angle / steerAngle, -1f, 1f));
    }

    void Stroke(int side)
    {
        float interval = Time.time - lastStrokeTime;
        float impulse;

        if (lastSide == 0)
        {
            impulse = baseImpulse;
            LastFeedback = "";
        }
        else if (side == lastSide)
        {
            Combo = 0;
            impulse = badImpulse;
            LastFeedback = "Ta pati pus\u0117!";
        }
        else if (interval < minInterval)
        {
            Combo = 0;
            impulse = badImpulse;
            LastFeedback = "Per greitai!";
        }
        else if (interval > maxInterval)
        {
            Combo = 0;
            impulse = baseImpulse;
            LastFeedback = "Per l\u0117tai";
        }
        else
        {
            Combo = Mathf.Min(Combo + 1, maxCombo);
            impulse = baseImpulse * (1f + Combo * comboBonus);
            LastFeedback = Combo >= maxCombo ? "Tobulas ritmas!" : "Gerai";
        }

        lastSide = side;
        lastStrokeTime = Time.time;
        rb.AddForce(-(Vector2)transform.up * impulse * rb.mass, ForceMode2D.Impulse);
    }

    void AIStroke()
    {
        int side = lastSide == 0 ? 1 : -lastSide;
        Stroke(side);

        bool good = Random.value < aiSkill;
        float next = good ? Random.Range(minInterval + 0.04f, maxInterval - 0.04f)
                          : Random.Range(maxInterval + 0.02f, maxInterval + 0.2f);
        aiNextStroke = Time.time + next;
    }

    void SetPaddlingAnim(bool on)
    {
        if (kayak != null && kayak.animator != null) kayak.animator.SetBool("IsPaddling", on);
    }
}