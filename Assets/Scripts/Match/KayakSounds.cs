using UnityEngine;

[RequireComponent(typeof(KayakController))]
public class KayakSounds : MonoBehaviour
{
    [Header("Garsai")]
    public AudioClip[] paddleClips;
    public AudioClip bumpClip;
    public AudioClip capsizeClip;

    [Header("Irklavimas")]
    public float strokeInterval = 0.45f;
    [Range(0f, 1f)] public float paddleVolume = 0.35f;
    [Range(0f, 1f)] public float sprintPaddleVolume = 0.6f;
    public float sprintPitch = 1.15f;
    public float pitchVariation = 0.08f;

    [Header("Susidurimas")]
    public float minBumpSpeed = 1.5f;
    public float fullBumpSpeed = 6f;
    [Range(0f, 1f)] public float bumpVolume = 1f;
    public float bumpCooldown = 0.3f;

    [Header("Apvirtimas")]
    [Range(0f, 1f)] public float capsizeVolume = 0.9f;

    [Header("Atstumas iki kameros")]
    public float fullVolumeDistance = 8f;
    public float silentDistance = 28f;

    KayakController kayak;
    CapsizeController capsize;
    Animator animator;
    AudioSource paddleSource;
    AudioSource fxSource;
    bool hasPaddleParam;
    bool wasCapsized;
    float nextStroke;
    float lastBump = -10f;

    void Awake()
    {
        kayak = GetComponent<KayakController>();
        capsize = GetComponent<CapsizeController>();
        animator = kayak.animator != null ? kayak.animator : GetComponent<Animator>();

        paddleSource = gameObject.AddComponent<AudioSource>();
        paddleSource.playOnAwake = false;
        fxSource = gameObject.AddComponent<AudioSource>();
        fxSource.playOnAwake = false;

        if (animator != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == "IsPaddling") hasPaddleParam = true;
    }

    void Update()
    {
        if (PauseMenu.IsPaused) return;

        bool capsized = capsize != null && capsize.IsCapsized;
        if (capsized && !wasCapsized) PlayFx(capsizeClip, capsizeVolume);
        wasCapsized = capsized;

        bool paddling = kayak.playerControlled && !capsized && hasPaddleParam && animator.GetBool("IsPaddling");
        if (!paddling)
        {
            nextStroke = 0f;
            return;
        }

        if (Time.time < nextStroke) return;

        bool sprint = kayak.IsSprinting;
        float speedFactor = animator.speed > 0.01f ? animator.speed : 1f;
        nextStroke = Time.time + strokeInterval / speedFactor;

        if (paddleClips == null || paddleClips.Length == 0) return;
        AudioClip clip = paddleClips[Random.Range(0, paddleClips.Length)];
        float pitch = (sprint ? sprintPitch : 1f) + Random.Range(-pitchVariation, pitchVariation);
        paddleSource.pitch = pitch;
        paddleSource.PlayOneShot(clip, (sprint ? sprintPaddleVolume : paddleVolume) * DistanceVolume() * GameSettings.EffectsVolume);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        KayakController other = collision.collider.GetComponentInParent<KayakController>();
        if (other == null || other == kayak) return;
        if (string.CompareOrdinal(name, other.name) > 0) return;
        if (Time.time - lastBump < bumpCooldown) return;

        float speed = collision.relativeVelocity.magnitude;
        if (speed < minBumpSpeed) return;

        lastBump = Time.time;
        float strength = Mathf.InverseLerp(minBumpSpeed, fullBumpSpeed, speed);
        PlayFx(bumpClip, bumpVolume * Mathf.Lerp(0.35f, 1f, strength));
    }

    void PlayFx(AudioClip clip, float volume)
    {
        if (clip == null) return;
        fxSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        fxSource.PlayOneShot(clip, volume * DistanceVolume() * GameSettings.EffectsVolume);
    }

    float DistanceVolume()
    {
        Camera cam = Camera.main;
        if (cam == null) return 1f;
        float d = Vector2.Distance(cam.transform.position, transform.position);
        return 1f - Mathf.InverseLerp(fullVolumeDistance, silentDistance, d);
    }
}