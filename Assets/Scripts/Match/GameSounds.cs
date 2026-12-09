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

    [Header("Garsumas")]
    [Range(0f, 1f)] public float whistleVolume = 1f;
    [Range(0f, 1f)] public float shotVolume = 0.8f;
    [Range(0f, 1f)] public float frameHitVolume = 1f;
    [Range(0f, 1f)] public float saveVolume = 1f;
    [Range(0f, 1f)] public float goalVolume = 1f;

    [Header("Ivairumas (svilpukui netaikoma)")]
    public float minPitch = 0.95f;  
    public float maxPitch = 1.05f;

    AudioSource source;         
    AudioSource whistleSource; 

    void Awake()
    {
        Instance = this;

        source = GetComponent<AudioSource>();
        source.playOnAwake = false;

        whistleSource = gameObject.AddComponent<AudioSource>();
        whistleSource.playOnAwake = false;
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
    }

    void OnDisable()
    {
        Ball.Thrown -= OnThrown;
        Ball.FrameHit -= OnFrameHit;
        Ball.Saved -= OnSaved;
        Ball.GoalScored -= OnGoal;
    }

    public static void PlayWhistle()
    {
        if (Instance == null || Instance.whistleClip == null) return;
        Instance.whistleSource.PlayOneShot(Instance.whistleClip, Instance.whistleVolume);
    }

    void OnThrown(BallHandler thrower) { Play(shotClip, shotVolume); }
    void OnFrameHit(Goal goal) { Play(frameHitClip, frameHitVolume); }
    void OnSaved(BallHandler keeper) { Play(saveClip, saveVolume); }
    void OnGoal(Goal goal) { Play(goalClip, goalVolume); }

    void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        source.pitch = Random.Range(minPitch, maxPitch);
        source.PlayOneShot(clip, volume);
    }
}
