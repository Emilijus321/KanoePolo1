using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameSounds : MonoBehaviour
{
    public static GameSounds Instance { get; private set; }

    [Header("Garsai")]
    public AudioClip whistleClip;
    public AudioClip shotClip;
    public AudioClip frameHitClip;
    public AudioClip saveClip;
    public AudioClip goalClip;
    public AudioClip catchClip;
    public AudioClip ballSplashClip;

    [Header("Fonas")]
    public AudioClip ambienceClip;
    public AudioClip crowdMurmurClip;
    [Range(0f, 1f)] public float ambienceVolume = 0.35f;
    [Range(0f, 1f)] public float crowdMurmurVolume = 0.3f;

    [Header("Minia")]
    public AudioClip crowdCheerClip;
    public AudioClip crowdOoohClip;
    public AudioClip crowdApplauseClip;
    [Range(0f, 1f)] public float crowdCheerVolume = 0.9f;
    [Range(0f, 1f)] public float crowdOoohVolume = 0.8f;
    [Range(0f, 1f)] public float crowdApplauseVolume = 0.6f;

    [Header("Garsumas")]
    [Range(0f, 1f)] public float whistleVolume = 1f;
    [Range(0f, 1f)] public float shotVolume = 0.8f;
    [Range(0f, 1f)] public float frameHitVolume = 1f;
    [Range(0f, 1f)] public float saveVolume = 1f;
    [Range(0f, 1f)] public float goalVolume = 1f;
    [Range(0f, 1f)] public float catchVolume = 0.7f;
    [Range(0f, 1f)] public float ballSplashVolume = 0.8f;
    public float fullSplashSpeed = 10f;

    [Header("Rungtyniu pabaiga")]
    public int finalWhistleCount = 3;
    public float finalWhistleGap = 0.5f;

    [Header("Ivairumas (svilpukui netaikoma)")]
    public float minPitch = 0.95f;
    public float maxPitch = 1.05f;

    AudioSource source;
    AudioSource whistleSource;
    AudioSource crowdSource;
    AudioSource ambienceSource;
    AudioSource murmurSource;

    void Awake()
    {
        Instance = this;

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;

        whistleSource = gameObject.AddComponent<AudioSource>();
        whistleSource.playOnAwake = false;

        crowdSource = gameObject.AddComponent<AudioSource>();
        crowdSource.playOnAwake = false;

        ambienceSource = CreateLoop(ambienceClip);
        murmurSource = CreateLoop(crowdMurmurClip);
        ApplyLoopVolumes();
    }

    AudioSource CreateLoop(AudioClip clip)
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = true;
        s.clip = clip;
        if (clip != null) s.Play();
        return s;
    }

    void ApplyLoopVolumes()
    {
        if (ambienceSource != null) ambienceSource.volume = ambienceVolume * GameSettings.EffectsVolume;
        if (murmurSource != null) murmurSource.volume = crowdMurmurVolume * GameSettings.EffectsVolume;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnEnable()
    {
        Ball.Thrown += OnThrown;
        Ball.FrameHit += OnFrameHit;
        Ball.Saved += OnSaved;
        Ball.GoalScored += OnGoal;
        Ball.Caught += OnCaught;
        Ball.Landed += OnLanded;
        GameSettings.Changed += ApplyLoopVolumes;
    }

    void OnDisable()
    {
        Ball.Thrown -= OnThrown;
        Ball.FrameHit -= OnFrameHit;
        Ball.Saved -= OnSaved;
        Ball.GoalScored -= OnGoal;
        Ball.Caught -= OnCaught;
        Ball.Landed -= OnLanded;
        GameSettings.Changed -= ApplyLoopVolumes;
    }

    public static void PlayWhistle()
    {
        if (Instance == null || Instance.whistleClip == null) return;
        Instance.whistleSource.PlayOneShot(Instance.whistleClip, Instance.whistleVolume * GameSettings.EffectsVolume);
    }

    public static void PlayFinalWhistle()
    {
        if (Instance == null || Instance.whistleClip == null) return;
        Instance.StartCoroutine(Instance.FinalWhistleRoutine());
    }

    IEnumerator FinalWhistleRoutine()
    {
        for (int i = 0; i < finalWhistleCount; i++)
        {
            whistleSource.PlayOneShot(whistleClip, whistleVolume * GameSettings.EffectsVolume);
            yield return new WaitForSecondsRealtime(finalWhistleGap);
        }
    }

    void OnThrown(BallHandler thrower) { Play(shotClip, shotVolume); }
    void OnCaught(BallHandler handler) { Play(catchClip, catchVolume); }

    void OnFrameHit(Goal goal)
    {
        Play(frameHitClip, frameHitVolume);
        PlayCrowd(crowdOoohClip, crowdOoohVolume);
    }

    void OnSaved(BallHandler keeper)
    {
        Play(saveClip, saveVolume);
        PlayCrowd(crowdApplauseClip, crowdApplauseVolume);
    }

    void OnGoal(Goal goal)
    {
        Play(goalClip, goalVolume);
        PlayCrowd(crowdCheerClip, crowdCheerVolume);
    }

    void OnLanded(Vector2 position, float impactSpeed)
    {
        float strength = Mathf.InverseLerp(0f, fullSplashSpeed, impactSpeed);
        Play(ballSplashClip, ballSplashVolume * Mathf.Lerp(0.3f, 1f, strength));
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        source.pitch = Random.Range(minPitch, maxPitch);
        source.PlayOneShot(clip, volume * GameSettings.EffectsVolume);
    }

    void PlayCrowd(AudioClip clip, float volume)
    {
        if (clip == null) return;
        crowdSource.Stop();
        crowdSource.pitch = Random.Range(minPitch, maxPitch);
        crowdSource.PlayOneShot(clip, volume * GameSettings.EffectsVolume);
    }
}
