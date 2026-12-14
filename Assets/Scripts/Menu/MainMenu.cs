using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Scenos")]
    public string gameSceneName = "SampleScene";
    public string tournamentSceneName = "Tournament";

    [Header("Langai")]
    public GameObject mainPanel;
    public GameObject rulesPanel;
    public GameObject controlsPanel;
    public GameObject settingsPanel;

    [Header("Mygtukai")]
    public Button playButton;
    public Button tournamentButton;
    public Button rulesButton;
    public Button controlsButton;
    public Button settingsButton;
    public Button exitButton;
    public Button[] backButtons;

    void Awake()
    {
        Time.timeScale = 1f;
    }

    void Start()
    {
        Bind(playButton, Play);
        Bind(tournamentButton, OpenTournament);
        Bind(rulesButton, () => Show(rulesPanel));
        Bind(controlsButton, () => Show(controlsPanel));
        Bind(settingsButton, () => Show(settingsPanel));
        Bind(exitButton, Exit);
        if (backButtons != null)
            foreach (Button b in backButtons) Bind(b, ShowMain);

        ShowMain();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            ShowMain();
    }

    static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    public void Play()
    {
        TournamentMatch.Pending = false;
        SceneManager.LoadScene(gameSceneName);
    }

    public void ShowMain()
    {
        Show(mainPanel);
    }
    public void OpenTournament()
    {
        SceneManager.LoadScene(tournamentSceneName);
    }

    void Show(GameObject panel)
    {
        SetActive(mainPanel, panel == mainPanel);
        SetActive(rulesPanel, panel == rulesPanel);
        SetActive(controlsPanel, panel == controlsPanel);
        SetActive(settingsPanel, panel == settingsPanel);

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }

    public void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
