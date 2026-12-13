using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class KayakController : MonoBehaviour
{
    [Header("Judejimas")]
    public float paddleForce = 8f;
    public float backForce = 4f;
    public float turnSpeed = 120f;
    public float sidewaysGrip = 2f;

    [Range(0f, 1f)]
    public float turnWhileHolding = 0.5f;

    [Header("Sprintas (Left Shift)")]
    public float sprintForce = 13f;
    public float sprintDistance = 17.5f;
    public float staminaRegenTime = 15f;
    public float regenDelay = 3f;
    [Range(0f, 1f)]
    public float minStaminaToSprint = 0.25f;
    public float sprintAnimSpeed = 1.6f;

    [Header("Stumimas su sprintu")]
    public float sprintPushBoost = 2.2f;
    public float pushStaminaTime = 4f;
    public float frontContactAngle = 60f;

    [Header("Animacija ir rodikliai")]
    public bool playerControlled = true;
    public Animator animator;
    public StaminaBar staminaBar;

    public bool IsPaddlingInput => forwardInput != 0f || turnInput != 0f;
    public float Stamina { get; private set; } = 1f;
    public bool IsSprinting { get; private set; }
    public bool IsExhausted { get; private set; }
    public float ForwardInput => forwardInput;
    public bool IsSprintPushing => IsSprinting && Time.time - lastFrontContact < 0.15f;

    Rigidbody2D rb;
    float baseMass;
    PaddleBlock paddleBlock;
    BallHandler ballHandler;
    CapsizeController capsize;
    Goalkeeper goalkeeper;
    Fatigue fatigue;
    RhythmPaddle rhythm;
    float forwardInput;
    float turnInput;
    float lastSprintTime = -10f;
    float lastFrontContact = -10f;

    float aiForward;
    float aiTurn;
    bool aiSprint;

    public void SetAIInput(float forward, float turn)
    {
        aiForward = Mathf.Clamp(forward, -1f, 1f);
        aiTurn = Mathf.Clamp(turn, -1f, 1f);
    }

    public void SetAISprint(bool on)
    {
        aiSprint = on;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseMass = rb.mass;
        paddleBlock = GetComponent<PaddleBlock>();
        ballHandler = GetComponent<BallHandler>();
        capsize = GetComponent<CapsizeController>();
        goalkeeper = GetComponent<Goalkeeper>();
        fatigue = GetComponent<Fatigue>();
        rhythm = GetComponent<RhythmPaddle>();
        rb.gravityScale = 0f;
        rb.linearDamping = 1.5f;
        rb.angularDamping = 3f;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || PauseMenu.IsPaused) return;

        bool capsized = capsize != null && capsize.IsCapsized;
        bool inGoal = goalkeeper != null && goalkeeper.LocksMovement;
        bool blocking = paddleBlock != null && paddleBlock.Locked;

        if (capsized || inGoal || blocking)
        {
            forwardInput = 0f;
            turnInput = 0f;
            IsSprinting = false;
            if (animator != null)
            {
                animator.SetBool("IsPaddling", false);
                animator.speed = 1f;
            }
            UpdateBar();
            return;
        }

        bool holdingBall = ballHandler != null && ballHandler.HasBall && !ballHandler.BallOnDeck;

        if (!playerControlled)
        {
            forwardInput = aiForward;
            turnInput = aiTurn;

            if (holdingBall)
            {
                forwardInput = 0f;
                turnInput *= turnWhileHolding;
                if (animator != null) animator.SetBool("IsPaddling", false);
            }
            else if (animator != null && (rhythm == null || !rhythm.Active))
                animator.SetBool("IsPaddling", forwardInput != 0f || turnInput != 0f);

            IsSprinting = UpdateSprintState(aiSprint, holdingBall);
            if (animator != null) animator.speed = IsSprinting ? sprintAnimSpeed : 1f;
            UpdateBar();
            return;
        }

        forwardInput = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        turnInput = (kb.aKey.isPressed ? 1f : 0f) - (kb.dKey.isPressed ? 1f : 0f);
        bool sprintHeld = kb.leftShiftKey.isPressed;

        if (holdingBall)
        {
            forwardInput = 0f;
            turnInput *= turnWhileHolding;
        }

        IsSprinting = UpdateSprintState(sprintHeld, holdingBall);

        if (animator != null)
        {
            animator.SetBool("IsPaddling", !holdingBall && (forwardInput != 0f || turnInput != 0f));
            animator.speed = IsSprinting ? sprintAnimSpeed : 1f;
        }

        UpdateBar();
    }

    bool UpdateSprintState(bool wanted, bool holdingBall)
    {
        float limit = StaminaLimit();
        if (Stamina > limit) Stamina = limit;

        if (IsExhausted && limit > 0f && Stamina >= Mathf.Min(minStaminaToSprint, limit))
            IsExhausted = false;

        return wanted && forwardInput > 0f && !holdingBall && !IsExhausted && Stamina > 0f && limit > 0f;
    }

    void UpdateBar()
    {
        if (staminaBar != null) staminaBar.SetValue(Stamina, StaminaLimit(), IsExhausted);
    }

    void FixedUpdate()
    {
        if (goalkeeper != null && goalkeeper.LocksMovement)
        {
            UpdateStamina(Time.fixedDeltaTime);
            return;
        }

        Vector2 forward = -transform.up;
        float force;
        if (forwardInput > 0f)
            force = IsSprinting ? sprintForce : paddleForce;
        else
            force = backForce;
        float massScale = rb.mass / baseMass;
        if (forwardInput > 0f && IsSprintPushing) force *= sprintPushBoost;
        if (fatigue != null) force *= fatigue.SpeedFactor;
        rb.AddForce(forward * forwardInput * force * massScale);

        rb.MoveRotation(rb.rotation + turnInput * turnSpeed * Time.fixedDeltaTime);

        Vector2 right = transform.right;
        float sideways = Vector2.Dot(rb.linearVelocity, right);
        rb.AddForce(-right * sideways * sidewaysGrip * massScale);

        UpdateStamina(Time.fixedDeltaTime);
    }

    void UpdateStamina(float dt)
    {
        if (IsSprinting)
        {
            float distance = rb.linearVelocity.magnitude * dt;
            float drain = distance / sprintDistance;
            if (IsSprintPushing) drain = Mathf.Max(drain, dt / pushStaminaTime);
            Stamina = Mathf.Max(0f, Stamina - drain);
            lastSprintTime = Time.time;

            if (Stamina <= 0f)
            {
                IsExhausted = true;
                IsSprinting = false;
            }
        }
        else if (Time.time - lastSprintTime > regenDelay)
        {
            Stamina = Mathf.Min(StaminaLimit(), Stamina + dt / staminaRegenTime);
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.collider.GetComponentInParent<KayakController>() == null) return;

        Vector2 forward = -transform.up;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 dir = (collision.GetContact(i).point - rb.position).normalized;
            if (Vector2.Angle(forward, dir) <= frontContactAngle)
            {
                lastFrontContact = Time.time;
                return;
            }
        }
    }

    float StaminaLimit()
    {
        return fatigue != null ? fatigue.Main : 1f;
    }
}