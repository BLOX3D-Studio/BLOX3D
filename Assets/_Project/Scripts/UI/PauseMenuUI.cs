using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PauseMenuUI : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("Buttons")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button closeSettingsButton;

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private SceneLoader sceneLoader;

    private void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        if (gameManager == null)
        {
            gameManager = FindObjectOfType<GameManager>();
        }

        if (sceneLoader == null)
        {
            sceneLoader = FindObjectOfType<SceneLoader>();
        }

        AddButtonListeners();
        SetPauseVisible(false);
        SetSettingsVisible(false);
    }

    private void OnEnable()
    {
        LocalizationManager.LanguageChanged += RefreshLanguage;
        RefreshLanguage();
    }

    private void OnDisable()
    {
        LocalizationManager.LanguageChanged -= RefreshLanguage;
    }

    private void Update()
    {
        if (WasPausePressed())
        {
            TogglePause();
        }
    }

    private void OnDestroy()
    {
        IsPaused = false;
        Time.timeScale = 1f;
    }

    public void Configure(
        GameManager newGameManager,
        SceneLoader newSceneLoader,
        Button newContinueButton,
        Button newRestartButton,
        Button newMainMenuButton,
        Button newSettingsButton,
        Button newQuitButton,
        Button newCloseSettingsButton,
        GameObject newPausePanel,
        GameObject newSettingsPanel)
    {
        gameManager = newGameManager;
        sceneLoader = newSceneLoader;
        continueButton = newContinueButton;
        restartButton = newRestartButton;
        mainMenuButton = newMainMenuButton;
        settingsButton = newSettingsButton;
        quitButton = newQuitButton;
        closeSettingsButton = newCloseSettingsButton;
        pausePanel = newPausePanel;
        settingsPanel = newSettingsPanel;
    }

    public void TogglePause()
    {
        if (IsPaused)
        {
            Continue();
        }
        else
        {
            OpenPause();
        }
    }

    public void OpenPause()
    {
        // Time.timeScale stops gameplay animation, while UI still works because it uses Unity's UI event system.
        if (gameManager != null && gameManager.IsLevelComplete)
        {
            return;
        }

        IsPaused = true;
        Time.timeScale = 0f;
        SetPauseVisible(true);
        SetSettingsVisible(false);
        AudioManager.EnsureExists().PlayPauseSound();
    }

    public void Continue()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SetPauseVisible(false);
        SetSettingsVisible(false);
        AudioManager.EnsureExists().PlayPauseSound();
    }

    public void RestartLevel()
    {
        Continue();

        if (gameManager != null)
        {
            gameManager.RestartLevel();
        }
        else if (sceneLoader != null)
        {
            sceneLoader.RestartCurrentScene();
        }
    }

    public void LoadMainMenu()
    {
        Continue();

        if (sceneLoader != null)
        {
            sceneLoader.LoadMainMenu();
        }
    }

    public void ShowSettings(bool visible)
    {
        SetSettingsVisible(visible);
    }

    public void Quit()
    {
        Continue();

        if (sceneLoader != null)
        {
            sceneLoader.QuitGame();
        }
    }

    private void AddButtonListeners()
    {
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(Continue);
        }

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(RestartLevel);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(LoadMainMenu);
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(() => ShowSettings(true));
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(Quit);
        }

        if (closeSettingsButton != null)
        {
            closeSettingsButton.onClick.AddListener(() => ShowSettings(false));
        }
    }

    private void RefreshLanguage()
    {
        SetButtonText(continueButton, "continue");
        SetButtonText(restartButton, "restart_level");
        SetButtonText(mainMenuButton, "main_menu");
        SetButtonText(settingsButton, "settings");
        SetButtonText(quitButton, "quit_game");
        SetButtonText(closeSettingsButton, "close");
    }

    private void SetButtonText(Button button, string key)
    {
        if (button == null)
        {
            return;
        }

        Text text = button.GetComponentInChildren<Text>();
        if (text != null)
        {
            text.text = LocalizationManager.Get(key);
        }
    }

    private void SetPauseVisible(bool visible)
    {
        if (pausePanel != null)
        {
            pausePanel.SetActive(visible);
        }
    }

    private void SetSettingsVisible(bool visible)
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(visible);
        }
    }

    private bool WasPausePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            return true;
        }
#endif

        return false;
    }
}
