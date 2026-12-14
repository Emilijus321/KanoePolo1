using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    [Header("Garsas")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider effectsSlider;
    public TMP_Text masterValue;
    public TMP_Text musicValue;
    public TMP_Text effectsValue;

    [Header("Rungtynes")]
    public TMP_Dropdown periodDropdown;
    public TMP_Dropdown difficultyDropdown;
    public TMP_Text periodNote;

    [Header("Ekranas")]
    public TMP_Dropdown resolutionDropdown;
    public Toggle fullscreenToggle;

    readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    bool listening;

    void OnEnable()
    {
        BuildResolutions();
        Refresh();
        if (!listening) AddListeners();
    }

    void AddListeners()
    {
        listening = true;

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => { GameSettings.SetMasterVolume(v); UpdateLabels(); });
        if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { GameSettings.SetMusicVolume(v); UpdateLabels(); });
        if (effectsSlider != null) effectsSlider.onValueChanged.AddListener(v => { GameSettings.SetEffectsVolume(v); UpdateLabels(); });

        if (periodDropdown != null)
            periodDropdown.onValueChanged.AddListener(i => GameSettings.SetPeriodMinutes(GameSettings.PeriodOptions[i]));

        if (difficultyDropdown != null)
            difficultyDropdown.onValueChanged.AddListener(i => GameSettings.SetDifficulty((DifficultyLevel)i));

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.AddListener(i =>
                GameSettings.SetResolution(resolutions[i].x, resolutions[i].y, GameSettings.Fullscreen));

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.AddListener(on =>
                GameSettings.SetResolution(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight, on));
    }

    void Refresh()
    {
        SetupSlider(masterSlider, GameSettings.MasterVolume);
        SetupSlider(musicSlider, GameSettings.MusicVolume);
        SetupSlider(effectsSlider, GameSettings.EffectsVolume);
        UpdateLabels();

        if (periodDropdown != null)
        {
            List<string> options = new List<string>();
            foreach (int m in GameSettings.PeriodOptions) options.Add(m + " min");
            periodDropdown.ClearOptions();
            periodDropdown.AddOptions(options);
            int index = System.Array.IndexOf(GameSettings.PeriodOptions, GameSettings.PeriodMinutes);
            periodDropdown.SetValueWithoutNotify(Mathf.Max(0, index));
        }

        if (difficultyDropdown != null)
        {
            difficultyDropdown.ClearOptions();
            difficultyDropdown.AddOptions(new List<string> { "Easy", "Normal", "Hard" });
            difficultyDropdown.SetValueWithoutNotify((int)GameSettings.Difficulty);
        }

        if (periodNote != null) periodNote.gameObject.SetActive(GameManager.Instance != null);

        if (resolutionDropdown != null)
        {
            List<string> options = new List<string>();
            int current = 0;
            for (int i = 0; i < resolutions.Count; i++)
            {
                options.Add(resolutions[i].x + " x " + resolutions[i].y);
                if (resolutions[i].x == GameSettings.ResolutionWidth && resolutions[i].y == GameSettings.ResolutionHeight)
                    current = i;
            }
            resolutionDropdown.ClearOptions();
            resolutionDropdown.AddOptions(options);
            resolutionDropdown.SetValueWithoutNotify(current);
        }

        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
    }

    void SetupSlider(Slider slider, float value)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
    }

    void UpdateLabels()
    {
        SetPercent(masterValue, GameSettings.MasterVolume);
        SetPercent(musicValue, GameSettings.MusicVolume);
        SetPercent(effectsValue, GameSettings.EffectsVolume);
    }

    static void SetPercent(TMP_Text label, float value)
    {
        if (label != null) label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    void BuildResolutions()
    {
        resolutions.Clear();
        foreach (Resolution r in Screen.resolutions)
        {
            Vector2Int v = new Vector2Int(r.width, r.height);
            if (!resolutions.Contains(v)) resolutions.Add(v);
        }

        Vector2Int saved = new Vector2Int(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight);
        if (!resolutions.Contains(saved)) resolutions.Add(saved);

        resolutions.Sort((a, b) => b.x != a.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
    }
}