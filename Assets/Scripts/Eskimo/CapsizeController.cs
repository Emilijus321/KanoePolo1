using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BallHandler))]
public class CapsizeController : MonoBehaviour
{
    [Header("Apvertimas (F)")]
    public float pushRange = 1.8f;            
    public bool onlyBallCarrier = true;        
    public float pushCooldown = 1f;         
    [Range(0f, 1f)]
    public float dropBallChance = 0.33f;     
    public float dropDistance = 1.2f;        
    public float dropRegrabDelay = 3f;         

    [Header("Laikai (turi sutapti su animaciju trukme)")]
    public float capsizeTime = 0.67f;          
    public float underwaterTime = 1.5f;        
    public float rollUpTime = 0.67f;           

    [Header("Vaizdas")]
    public Animator animator;                  
    public SpriteRenderer kayakRenderer;   
    public bool animationFallsLeft = true;    
    public Color capsizedTint = new Color(0.45f, 0.45f, 0.6f);

    public bool IsCapsized { get; private set; }

    BallHandler handler;
    Rigidbody2D rb;
    float lastPushTime = -10f;
    bool animCapsizeParam;
    bool animCapsizeTrigger;
    Color normalColor = Color.white;

    void Awake()
    {
        handler = GetComponent<BallHandler>();
        rb = GetComponent<Rigidbody2D>();
        if (animator == null) animator = GetComponent<Animator>();
        if (kayakRenderer == null) kayakRenderer = GetComponent<SpriteRenderer>();
        if (kayakRenderer != null) normalColor = kayakRenderer.color;

        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            { 
               if (p.name == "IsCapsized") animCapsizeParam = true;
               if (p.name == "CapsizeTrigger") animCapsizeTrigger = true;
            }

        }
    }

    void Update()
    {
        if (PauseMenu.IsPaused || !handler.playerControlled) return;

        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            TryCapsizeNearest();
    }

    public bool TryCapsizeNearest()
    {
        if (GoalRestart.Active || OutOfBounds.SetPieceActive) return false;
        if (IsCapsized || handler.HasBall) return false;          
        if (Time.time - lastPushTime < pushCooldown) return false;

        CapsizeController target = null;
        float bestDistance = pushRange;

        foreach (BallHandler h in BallHandler.All)
        {
            if (h == handler || h.team == handler.team) continue;
            if (onlyBallCarrier && !h.HasBall) continue;
            if (h == OutOfBounds.ProtectedTaker) continue;

            CapsizeController c = h.GetComponent<CapsizeController>();
            if (c == null || c.IsCapsized) continue;

            float d = Vector2.Distance(handler.ReachCenter, h.ReachCenter);
            if (d < bestDistance)
            {
                bestDistance = d;
                target = c;
            }
        }

        if (target == null) return false;

        lastPushTime = Time.time;
        target.Capsize(handler.ReachCenter);
        Fatigue fatigue = GetComponent<Fatigue>();
        if (fatigue != null) fatigue.Spend(fatigue.pushCost);

        Vector2 toTarget = (Vector2)target.transform.position - (Vector2)transform.position;
        handler.PlayPush(Vector2.Dot(toTarget, -(Vector2)transform.right) >= 0f);
        return true;
    }
    public void Capsize(Vector2 pusherPosition)
    {
        if (IsCapsized) return;

        float side = Vector2.Dot(pusherPosition - (Vector2)transform.position, transform.right);
        Vector2 fallDirection = side >= 0f ? -(Vector2)transform.right : (Vector2)transform.right;

        bool fallsLeft = Vector2.Dot(fallDirection, transform.right) < 0f;
        bool flip = fallsLeft != animationFallsLeft;

        StartCoroutine(CapsizeRoutine(fallDirection, flip));
    }

    IEnumerator CapsizeRoutine(Vector2 fallDirection, bool flip)
    {
        IsCapsized = true;
        if (kayakRenderer != null)
        {
            kayakRenderer.flipX = flip;
            kayakRenderer.color = capsizedTint;
        }
        if (animCapsizeParam) animator.SetBool("IsCapsized", true);
        if (animCapsizeTrigger) animator.SetTrigger("CapsizeTrigger");
        if (rb != null) rb.linearVelocity *= 0.3f;

        if (handler.HasBall)
        {
            if (Random.value < dropBallChance)
            {
                Vector2 dropPosition = handler.ReachCenter + fallDirection * dropDistance;
                handler.Ball.DropAt(dropPosition, handler, dropRegrabDelay);
                Debug.Log(name + " apsiverte ir pamete kamuoli");
            }
            else
            {
                Debug.Log(name + " apsiverte, bet kamuoli islaike");
            }
        }

        yield return new WaitForSeconds(capsizeTime + underwaterTime);

        if (animCapsizeParam) animator.SetBool("IsCapsized", false);
        yield return new WaitForSeconds(rollUpTime);

        if (kayakRenderer != null)
        {
            kayakRenderer.color = normalColor;
            kayakRenderer.flipX = false;
        }
        IsCapsized = false;
    }
}
