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

    [Header("Animacija")]
    public Animator animator;         

    Rigidbody2D rb;
    float forwardInput;
    float turnInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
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

        if (animator != null)
            animator.SetBool("IsPaddling", forwardInput != 0f || turnInput != 0f);
    }

    void FixedUpdate()
    {
        Vector2 forward = -transform.up;
        float force = forwardInput > 0f ? paddleForce : backForce;
        rb.AddForce(forward * forwardInput * force);

        // Sukimas
        rb.MoveRotation(rb.rotation + turnInput * turnSpeed * Time.fixedDeltaTime);

        Vector2 right = transform.right;
        float sideways = Vector2.Dot(rb.linearVelocity, right);
        rb.AddForce(-right * sideways * sidewaysGrip);
    }
}
