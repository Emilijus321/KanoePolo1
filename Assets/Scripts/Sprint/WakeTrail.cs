using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class WakeTrail : MonoBehaviour
{
    public GameObject wakePrefab;

    [Header("Padetis")]
    public Vector2 sternOffset = new Vector2(0f, 1.3f);
    public float wakeHalfLength = 0.7f;

    [Header("Kada ir kiek")]
    public float minSpeed = 0.8f;
    public float fullSpeed = 6f;
    public float spawnDistance = 1.1f;

    [Header("Dydis")]
    public float minScale = 0.6f;
    public float maxScale = 1.1f;
    public float sprintScale = 1.3f;

    Rigidbody2D rb;
    KayakController kayak;
    CapsizeController capsize;
    Vector2 lastSpawn;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        kayak = GetComponent<KayakController>();
        capsize = GetComponent<CapsizeController>();
        lastSpawn = rb.position;
    }

    void Update()
    {
        if (wakePrefab == null) return;

        bool capsized = capsize != null && capsize.IsCapsized;
        float forwardSpeed = Vector2.Dot(rb.linearVelocity, -transform.up);

        if (capsized || forwardSpeed < minSpeed)
        {
            lastSpawn = rb.position;
            return;
        }

        if (Vector2.Distance(rb.position, lastSpawn) < spawnDistance) return;

        lastSpawn = rb.position;
        Spawn(forwardSpeed);
    }

    void Spawn(float speed)
    {
        float t = Mathf.InverseLerp(minSpeed, fullSpeed, speed);
        float scale = Mathf.Lerp(minScale, maxScale, t);
        if (kayak != null && kayak.IsSprinting) scale *= sprintScale;

        Vector3 position = transform.TransformPoint(sternOffset) + transform.up * (wakeHalfLength * scale);
        Quaternion rotation = transform.rotation * Quaternion.Euler(0f, 0f, 180f);

        GameObject wake = Instantiate(wakePrefab, position, rotation);
        wake.transform.localScale = wakePrefab.transform.localScale * scale;
    }
}
