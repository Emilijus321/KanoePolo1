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
    public Button mainMenuButton;

    [Header("Scenos")]
    public string mainMenuSceneName = "MainMenu";

    void Awake()
    {
        IsPaused = false;
        if (pauseOverlay != null) pauseOverlay.SetActive(false);
    }

    void Start()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(GoToMainMenu);
            mainMenuButton.interactable = Application.CanStreamedLevelBeLoaded(mainMenuSceneName);
        }

        if (settingsButton != null) settingsButton.interactable = false;
    }

    void Update()
    {
        bool escPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (!escPressed) return;

        if (GameManager.Instance != null && GameManager.Instance.State == MatchState.Finished) return;

        if (IsPaused) Resume();
        else Pause();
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

        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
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
        SceneManager.LoadScene(mainMenuSceneName);
    }

    void OnDestroy()
    {
        IsPaused = false;
    }
}