using UnityEngine;
public enum DifficultyLevel { Easy, Normal, Hard }

public static class GameSettings
{
    public static readonly int[] PeriodOptions = { 2, 5, 10 };
    public const int DisplayPeriodMinutes = 10;
    public static float ClockSpeed => (float)DisplayPeriodMinutes / Mathf.Max(1, PeriodMinutes);

    const string MasterKey = "Settings.Master";
    const string MusicKey = "Settings.Music";
    const string EffectsKey = "Settings.Effects";
    const string PeriodKey = "Settings.Period";
    const string WidthKey = "Settings.Width";
    const string HeightKey = "Settings.Height";
    const string FullscreenKey = "Settings.Fullscreen";
    const string DifficultyKey = "Settings.Difficulty";

    public static float MasterVolume { get; private set; } = 1f;
    public static float MusicVolume { get; private set; } = 0.7f;
    public static float EffectsVolume { get; private set; } = 1f;
    public static int PeriodMinutes { get; private set; } = 10;
    public static int ResolutionWidth { get; private set; }
    public static int ResolutionHeight { get; private set; }
    public static bool Fullscreen { get; private set; } = true;
    public static DifficultyLevel Difficulty { get; private set; } = DifficultyLevel.Normal;

    public static event System.Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Changed = null;
        Load();
    }

    static void Load()
    {
        MasterVolume = PlayerPrefs.GetFloat(MasterKey, 1f);
        MusicVolume = PlayerPrefs.GetFloat(MusicKey, 0.7f);
        EffectsVolume = PlayerPrefs.GetFloat(EffectsKey, 1f);
        PeriodMinutes = PlayerPrefs.GetInt(PeriodKey, 10);
        if (System.Array.IndexOf(PeriodOptions, PeriodMinutes) < 0) PeriodMinutes = 10;
        Difficulty = (DifficultyLevel)Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, 1), 0, 2);
        ResolutionWidth = PlayerPrefs.GetInt(WidthKey, Screen.width);
        ResolutionHeight = PlayerPrefs.GetInt(HeightKey, Screen.height);
        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        AudioListener.volume = MasterVolume;
    }

    public static void SetMasterVolume(float value)
    {
        MasterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterKey, MasterVolume);
        AudioListener.volume = MasterVolume;
        Save();
    }

    public static void SetMusicVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, MusicVolume);
        Save();
    }

    public static void SetEffectsVolume(float value)
    {
        EffectsVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(EffectsKey, EffectsVolume);
        Save();
    }

    public static void SetPeriodMinutes(int minutes)
    {
        PeriodMinutes = minutes;
        PlayerPrefs.SetInt(PeriodKey, PeriodMinutes);
        Save();
    }
    public static void SetDifficulty(DifficultyLevel level)
    {
        Difficulty = level;
        PlayerPrefs.SetInt(DifficultyKey, (int)level);
        Save();
    }

    public static void SetResolution(int width, int height, bool fullscreen)
    {
        ResolutionWidth = width;
        ResolutionHeight = height;
        Fullscreen = fullscreen;
        PlayerPrefs.SetInt(WidthKey, width);
        PlayerPrefs.SetInt(HeightKey, height);
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        Save();
    }

    static void Save()
    {
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}