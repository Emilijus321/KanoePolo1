using UnityEngine;

[System.Serializable]
public class DifficultyPreset
{
    [Header("Metimai")]
    [Range(0f, 1f)] public float perfectChance;
    [Range(0f, 1f)] public float goodChance;
    [Range(0f, 1f)] public float okChance;
    public Vector2 holdTime;
    public float shootMaxDistance;
    public float urgentShotClock;

    [Header("Vartininkas")]
    public float saveMultiplier;

    [Header("Reakcija ir agresyvumas")]
    public float capsizeTriesPerSecond;
    [Range(0f, 1f)] public float blockTryChance;
    [Range(0f, 1f)] public float fakeBiteChance;
    public float blockChanceMultiplier;
    [Range(0f, 1f)] public float keepChance;

    [Header("Laisvas kamuolys")]
    public int chasers;
    public float chaseSprintDistance;

    [Header("Startinis sprintas")]
    [Range(0f, 1f)] public float sprintSkill;
    public Vector2 sprintReaction;
    [Range(0f, 1f)] public float duelSkill;

    [Header("Greitis ir istverme")]
    public float speedMultiplier;
    public float staminaRegenTimeMultiplier;
    public float fatigueDrainMultiplier;
}

[DefaultExecutionOrder(-50)]
public class AIDifficulty : MonoBehaviour
{
    public static float OpponentRating = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        OpponentRating = -1f;
    }

    // ---------- Komanda ----------
    [Header("Komanda (jei auto - priesininkai pagal PlayerSwitcher)")]
    public bool autoDetectTeam = true;
    public TeamSide aiTeam = TeamSide.B;

    // ---------- Saliu jega ----------
    [Header("Saliu jega turnyre")]
    public float averageRating = 72f;
    public float ratingPerLevel = 46f;

    // ---------- Lygiai ----------
    [Header("Easy")]
    public DifficultyPreset easy = new DifficultyPreset
    {
        perfectChance = 0.08f,
        goodChance = 0.22f,
        okChance = 0.35f,
        holdTime = new Vector2(0.8f, 1.6f),
        shootMaxDistance = 6f,
        urgentShotClock = 6f,
        saveMultiplier = 0.65f,
        capsizeTriesPerSecond = 0.5f,
        blockTryChance = 0.45f,
        fakeBiteChance = 0.7f,
        blockChanceMultiplier = 0.7f,
        keepChance = 0.4f,
        chasers = 1,
        chaseSprintDistance = 6f,
        sprintSkill = 0.35f,
        sprintReaction = new Vector2(0.3f, 0.6f),
        duelSkill = 0.25f,
        speedMultiplier = 0.9f,
        staminaRegenTimeMultiplier = 1.25f,
        fatigueDrainMultiplier = 1.25f
    };

    [Header("Hard")]
    public DifficultyPreset hard = new DifficultyPreset
    {
        perfectChance = 0.45f,
        goodChance = 0.35f,
        okChance = 0.15f,
        holdTime = new Vector2(0.25f, 0.6f),
        shootMaxDistance = 9f,
        urgentShotClock = 15f,
        saveMultiplier = 1.35f,
        capsizeTriesPerSecond = 2.5f,
        blockTryChance = 0.95f,
        fakeBiteChance = 0.12f,
        blockChanceMultiplier = 1.5f,
        keepChance = 0.85f,
        chasers = 2,
        chaseSprintDistance = 1f,
        sprintSkill = 0.95f,
        sprintReaction = new Vector2(0.03f, 0.12f),
        duelSkill = 0.9f,
        speedMultiplier = 1.15f,
        staminaRegenTimeMultiplier = 0.75f,
        fatigueDrainMultiplier = 0.75f
    };

    public float Level { get; private set; }

    void Awake()
    {
        Level = (int)GameSettings.Difficulty;
        if (OpponentRating >= 0f) Level += (OpponentRating - averageRating) / ratingPerLevel;
        Level = Mathf.Clamp(Level, 0f, 2f);

        if (autoDetectTeam)
        {
            PlayerSwitcher sw = FindAnyObjectByType<PlayerSwitcher>();
            if (sw != null) aiTeam = sw.team == TeamSide.A ? TeamSide.B : TeamSide.A;
        }

        if (Level < 1f) Apply(easy, 1f - Level);
        else if (Level > 1f) Apply(hard, Level - 1f);
    }

    // ---------- Pritaikymas ----------
    void Apply(DifficultyPreset p, float k)
    {
        foreach (TeamAI t in FindObjectsByType<TeamAI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.team != aiTeam) continue;
            t.perfectChance = Mathf.Lerp(t.perfectChance, p.perfectChance, k);
            t.goodChance = Mathf.Lerp(t.goodChance, p.goodChance, k);
            t.okChance = Mathf.Lerp(t.okChance, p.okChance, k);
            t.holdTime = Vector2.Lerp(t.holdTime, p.holdTime, k);
            t.shootMaxDistance = Mathf.Lerp(t.shootMaxDistance, p.shootMaxDistance, k);
            t.urgentShotClock = Mathf.Lerp(t.urgentShotClock, p.urgentShotClock, k);
            t.chasers = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(t.chasers, p.chasers, k)));
        }

        float speed = Mathf.Lerp(1f, p.speedMultiplier, k);
        float regen = Mathf.Lerp(1f, p.staminaRegenTimeMultiplier, k);
        float drain = Mathf.Lerp(1f, p.fatigueDrainMultiplier, k);

        foreach (BallHandler h in FindObjectsByType<BallHandler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (h.team != aiTeam) continue;

            Goalkeeper gk = h.GetComponent<Goalkeeper>();
            if (gk != null) gk.saveMultiplier = Mathf.Lerp(gk.saveMultiplier, p.saveMultiplier, k);

            PlayerAI ai = h.GetComponent<PlayerAI>();
            if (ai != null)
            {
                ai.capsizeTriesPerSecond = Mathf.Lerp(ai.capsizeTriesPerSecond, p.capsizeTriesPerSecond, k);
                ai.chaseSprintDistance = Mathf.Lerp(ai.chaseSprintDistance, p.chaseSprintDistance, k);
            }

            PaddleBlock pb = h.GetComponent<PaddleBlock>();
            if (pb != null)
            {
                pb.aiTryChance = Mathf.Lerp(pb.aiTryChance, p.blockTryChance, k);
                pb.fakeBiteChance = Mathf.Lerp(pb.fakeBiteChance, p.fakeBiteChance, k);
                pb.chanceMultiplier = Mathf.Lerp(pb.chanceMultiplier, p.blockChanceMultiplier, k);
                pb.keepChance = Mathf.Lerp(pb.keepChance, p.keepChance, k);
            }

            RhythmPaddle rp = h.GetComponent<RhythmPaddle>();
            if (rp != null)
            {
                rp.aiSkill = Mathf.Lerp(rp.aiSkill, p.sprintSkill, k);
                rp.aiReaction = Vector2.Lerp(rp.aiReaction, p.sprintReaction, k);
            }

            KayakController kayak = h.GetComponent<KayakController>();
            if (kayak != null)
            {
                kayak.paddleForce *= speed;
                kayak.sprintForce *= speed;
                kayak.backForce *= speed;
                kayak.staminaRegenTime *= regen;
            }

            Fatigue f = h.GetComponent<Fatigue>();
            if (f != null)
            {
                f.drainPerSecond *= drain;
                f.paddleDrainPerSecond *= drain;
                f.sprintDrainPerMeter *= drain;
                f.contactDrainPerSecond *= drain;
            }
        }

        BallSprint bs = FindFirstObjectByType<BallSprint>();
        if (bs != null) bs.aiDuelSkill = Mathf.Lerp(bs.aiDuelSkill, p.duelSkill, k);
    }
}