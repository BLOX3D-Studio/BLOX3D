using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button levelSelectButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button closeHowToPlayButton;
    [SerializeField] private Button closeSettingsButton;
    [SerializeField] private Button closeLevelSelectButton;
    [SerializeField] private Button[] levelButtons;

    [Header("Panels")]
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject levelSelectPanel;

    [Header("Scene Loading")]
    [SerializeField] private SceneLoader sceneLoader;

    private void Awake()
    {
        AudioManager.EnsureExists();
        Time.timeScale = 1f;

        if (sceneLoader == null)
        {
            sceneLoader = FindObjectOfType<SceneLoader>();
        }

        AddButtonListeners();
    }

    private void OnEnable()
    {
        LocalizationManager.LanguageChanged += RefreshMenu;
        RefreshMenu();
    }

    private void OnDisable()
    {
        LocalizationManager.LanguageChanged -= RefreshMenu;
    }

    private void Start()
    {
        ShowHowToPlay(false);
        ShowSettings(false);
        ShowLevelSelect(false);
        if (SceneLoader.ConsumeOpenLevelSelectOnMainMenu())
        {
            ShowLevelSelect(true);
        }

        RefreshMenu();
    }

    public void Configure(
        SceneLoader newSceneLoader,
        Button newPlayButton,
        Button newHowToPlayButton,
        Button newSettingsButton,
        Button newQuitButton,
        Button newCloseHowToPlayButton,
        Button newCloseSettingsButton,
        GameObject newHowToPlayPanel,
        GameObject newSettingsPanel)
    {
        sceneLoader = newSceneLoader;
        playButton = newPlayButton;
        howToPlayButton = newHowToPlayButton;
        settingsButton = newSettingsButton;
        quitButton = newQuitButton;
        closeHowToPlayButton = newCloseHowToPlayButton;
        closeSettingsButton = newCloseSettingsButton;
        howToPlayPanel = newHowToPlayPanel;
        settingsPanel = newSettingsPanel;
    }

    public void ConfigureFull(
        SceneLoader newSceneLoader,
        Button newPlayButton,
        Button newContinueButton,
        Button newLevelSelectButton,
        Button newHowToPlayButton,
        Button newSettingsButton,
        Button newQuitButton,
        Button newCloseHowToPlayButton,
        Button newCloseSettingsButton,
        Button newCloseLevelSelectButton,
        Button[] newLevelButtons,
        GameObject newHowToPlayPanel,
        GameObject newSettingsPanel,
        GameObject newLevelSelectPanel)
    {
        Configure(newSceneLoader, newPlayButton, newHowToPlayButton, newSettingsButton, newQuitButton, newCloseHowToPlayButton, newCloseSettingsButton, newHowToPlayPanel, newSettingsPanel);
        continueButton = newContinueButton;
        levelSelectButton = newLevelSelectButton;
        closeLevelSelectButton = newCloseLevelSelectButton;
        levelButtons = newLevelButtons;
        levelSelectPanel = newLevelSelectPanel;
        RefreshMenu();
    }

    public void Play()
    {
        if (sceneLoader != null)
        {
            sceneLoader.LoadGameplayLevel(0);
        }
    }

    public void ContinueGame()
    {
        if (sceneLoader != null)
        {
            sceneLoader.LoadGameplayLevel(SaveManager.GetLastPlayedLevelIndex());
        }
    }

    public void ShowHowToPlay(bool visible)
    {
        if (howToPlayPanel != null)
        {
            howToPlayPanel.SetActive(visible);
        }
    }

    public void ShowSettings(bool visible)
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(visible);
        }
    }

    public void ShowLevelSelect(bool visible)
    {
        if (levelSelectPanel != null)
        {
            levelSelectPanel.SetActive(visible);
        }

        if (visible)
        {
            RefreshLevelButtons();
        }
    }

    public void Quit()
    {
        if (sceneLoader != null)
        {
            sceneLoader.QuitGame();
        }
    }

    private void AddButtonListeners()
    {
        if (playButton != null)
        {
            playButton.onClick.AddListener(Play);
        }

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(ContinueGame);
        }

        if (levelSelectButton != null)
        {
            levelSelectButton.onClick.AddListener(() => ShowLevelSelect(true));
        }

        if (howToPlayButton != null)
        {
            howToPlayButton.onClick.AddListener(() => ShowHowToPlay(true));
        }

        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(() => ShowSettings(true));
        }

        if (quitButton != null)
        {
            quitButton.onClick.AddListener(Quit);
        }

        if (closeHowToPlayButton != null)
        {
            closeHowToPlayButton.onClick.AddListener(() => ShowHowToPlay(false));
        }

        if (closeSettingsButton != null)
        {
            closeSettingsButton.onClick.AddListener(() => ShowSettings(false));
        }

        if (closeLevelSelectButton != null)
        {
            closeLevelSelectButton.onClick.AddListener(() => ShowLevelSelect(false));
        }

        if (levelButtons == null || sceneLoader == null)
        {
            return;
        }

        for (int i = 0; i < levelButtons.Length; i++)
        {
            int levelIndex = i;
            if (levelButtons[i] != null)
            {
                levelButtons[i].onClick.AddListener(() =>
                {
                    if (SaveManager.IsLevelUnlocked(levelIndex))
                    {
                        sceneLoader.LoadGameplayLevel(levelIndex);
                    }
                });
            }
        }
    }

    private void RefreshMenu()
    {
        SetButtonText(playButton, "play");
        SetButtonText(continueButton, "continue");
        SetButtonText(levelSelectButton, "level_select");
        SetButtonText(howToPlayButton, "how_to_play");
        SetButtonText(settingsButton, "settings");
        SetButtonText(quitButton, "quit");
        SetButtonText(closeHowToPlayButton, "close");
        SetButtonText(closeSettingsButton, "close");
        SetButtonText(closeLevelSelectButton, "close");
        RefreshLevelButtons();
    }

    private void RefreshLevelButtons()
    {
        if (levelButtons == null)
        {
            return;
        }

        for (int i = 0; i < levelButtons.Length; i++)
        {
            Button button = levelButtons[i];
            if (button == null)
            {
                continue;
            }

            bool unlocked = SaveManager.IsLevelUnlocked(i);
            button.interactable = unlocked;
            int stars = SaveManager.GetStars(i);
            string starText = stars > 0 ? "\n" + new string('*', stars) : string.Empty;
            string label = unlocked
                ? LocalizationManager.Get("level") + " " + (i + 1) + starText
                : LocalizationManager.Get("level") + " " + (i + 1) + "\n" + LocalizationManager.Get("locked_level");

            Text text = button.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
            }
        }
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
}
