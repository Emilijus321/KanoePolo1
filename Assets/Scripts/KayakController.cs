using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class KayakController : MonoBehaviour
{
    [Header("Judėjimas")]
    public float paddleForce = 8f;
    public float backForce = 4f;
    public float turnSpeed = 120f;
    public float sidewaysGrip = 2f;

    [Range(0f, 1f)]
    public float turnWhileHolding = 0.5f;

    [Header("Animacija")]
    public Animator animator;         

    Rigidbody2D rb;
    BallHandler ballHandler;
    float forwardInput;
    float turnInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ballHandler = GetComponent<BallHandler>();
        rb.gravityScale = 0f;         
        rb.linearDamping = 1.5f;     
        rb.angularDamping = 3f;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        forwardInput = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        turnInput = (kb.aKey.isPressed ? 1f : 0f) - (kb.dKey.isPressed ? 1f : 0f);

        bool holdingBall = ballHandler != null && ballHandler.HasBall;
        if (holdingBall)
        {
            forwardInput = 0f;
            turnInput *= turnWhileHolding;
        }

        if (animator != null)
            animator.SetBool("IsPaddling", !holdingBall && (forwardInput != 0f || turnInput != 0f));
    }

    void FixedUpdate()
    {
        Vector2 forward = -transform.up;
        float force = forwardInput > 0f ? paddleForce : backForce;
        rb.AddForce(forward * forwardInput * force);

        rb.MoveRotation(rb.rotation + turnInput * turnSpeed * Time.fixedDeltaTime);

        Vector2 right = transform.right;
        float sideways = Vector2.Dot(rb.linearVelocity, right);
        rb.AddForce(-right * sideways * sidewaysGrip);
    }
}
