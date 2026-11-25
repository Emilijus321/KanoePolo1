using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SplashEffect : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 12f;
    public float minDuration = 0.4f;      
    public float growth = 0.4f;          
    public bool fadeOut = true;

    SpriteRenderer sr;
    Vector3 baseScale;
    float startTime;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0) sr.sprite = frames[0];
    }

    void Start()
    {
        baseScale = transform.localScale;
        startTime = Time.time;
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) { Destroy(gameObject); return; }

        float duration = Mathf.Max(frames.Length / framesPerSecond, minDuration);
        float progress = (Time.time - startTime) / duration; 

        if (progress >= 1f) { Destroy(gameObject); return; }

        int frame = Mathf.Min(frames.Length - 1, (int)(progress * frames.Length));
        sr.sprite = frames[frame];

        transform.localScale = baseScale * (1f + growth * progress);

        if (fadeOut)
        {
            Color c = sr.color;
            c.a = 1f - progress * 0.7f;
            sr.color = c;
        }
    }
}
