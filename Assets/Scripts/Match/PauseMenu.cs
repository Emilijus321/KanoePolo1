using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("Meniu elementai")]
    public GameObject pauseOverlay;
    public Button resumeButton;
    public Button restartButton;
    public Button settingsButton;
    public Button controlsButton;
    public Button mainMenuButton;

    [Header("Nustatymai")]
    public GameObject settingsPanel;
    public Button settingsBackButton;

    [Header("Valdymas")]
    public GameObject controlsPanel;
    public Button controlsBackButton;

    [Header("Scenos")]
    public string mainMenuSceneName = "MainMenu";

    void Awake()
    {
        IsPaused = false;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        HideSubPanels();
    }

    void Start()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (settingsButton != null) settingsButton.onClick.AddListener(() => OpenSubPanel(settingsPanel));
        if (controlsButton != null) controlsButton.onClick.AddListener(() => OpenSubPanel(controlsPanel));
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSubPanels);
        if (controlsBackButton != null) controlsBackButton.onClick.AddListener(CloseSubPanels);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(GoToMainMenu);
            mainMenuButton.interactable = Application.CanStreamedLevelBeLoaded(mainMenuSceneName);
        }

        if (settingsButton != null) settingsButton.interactable = settingsPanel != null;
        if (controlsButton != null) controlsButton.interactable = controlsPanel != null;
    }

    void Update()
    {
        bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (!escPressed) return;

        if (GameManager.Instance != null && GameManager.Instance.State == MatchState.Finished) return;

        if (SubPanelOpen()) CloseSubPanels();
        else if (IsPaused) Resume();
        else Pause();
    }

    bool SubPanelOpen()
    {
        return (settingsPanel != null && settingsPanel.activeSelf) ||
               (controlsPanel != null && controlsPanel.activeSelf);
    }

    void HideSubPanels()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        if (pauseOverlay != null) pauseOverlay.SetActive(true);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        HideSubPanels();
        ClearSelection();
    }

    void OpenSubPanel(GameObject panel)
    {
        if (panel == null) return;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
        HideSubPanels();
        panel.SetActive(true);
        ClearSelection();
    }

    public void CloseSubPanels()
    {
        HideSubPanels();
        if (pauseOverlay != null) pauseOverlay.SetActive(true);
        ClearSelection();
    }

    public void Restart()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (TournamentMatch.IsTournament)
        {
            TournamentMatch.Pending = false;
            TournamentScreen.OpenHub = true;
            SceneManager.LoadScene("Tournament");
            return;
        }

        SceneManager.LoadScene(mainMenuSceneName);
    }

    static void ClearSelection()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void OnDestroy()
    {
        IsPaused = false;
    }
}