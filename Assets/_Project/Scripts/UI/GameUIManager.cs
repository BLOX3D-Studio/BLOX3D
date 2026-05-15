using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class GameUIManager : MonoBehaviour
{
    [Header("HUD")]
    [SerializeField] private Text moveCounterText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text levelInfoText;
    [SerializeField] private Text hintText;
    [SerializeField] private Text undoText;
    [SerializeField] private Button hintButton;
    [SerializeField] private GameObject tipsPanel;
    [SerializeField] private Text tipsTitleText;
    [SerializeField] private Text tipsBodyText;
    [SerializeField] private Button closeTipsButton;

    [Header("Level Complete")]
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private Text levelCompleteTitleText;
    [SerializeField] private Text finalMovesText;
    [SerializeField] private CanvasGroup levelCompleteGroup;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button restartLevelButton;
    [SerializeField] private Button levelSelectButton;
    [SerializeField] private Button mainMenuButton;

    private Coroutine levelCompleteRoutine;
    private Coroutine tipsRoutine;
    private int currentMoveCount;
    private float currentTime;
    private int currentLevelNumber = 1;
    private int currentTotalLevels = 1;
    private string currentLevelName = "Level";
    private LevelDefinition currentTipsLevel;

    private void Awake()
    {
        ApplyCompactGameplayLayout();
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

    public void Configure(Text newMoveCounterText, GameObject newLevelCompletePanel, Text newFinalMovesText, CanvasGroup newLevelCompleteGroup)
    {
        moveCounterText = newMoveCounterText;
        levelCompletePanel = newLevelCompletePanel;
        finalMovesText = newFinalMovesText;
        levelCompleteGroup = newLevelCompleteGroup;
    }

    public void ConfigurePolished(
        Text newMoveCounterText,
        Text newTimerText,
        Text newLevelInfoText,
        Text newHintText,
        Button newHintButton,
        GameObject newTipsPanel,
        Button newCloseTipsButton,
        GameObject newLevelCompletePanel,
        Text newLevelCompleteTitleText,
        Text newFinalMovesText,
        CanvasGroup newLevelCompleteGroup,
        Button newNextLevelButton,
        Button newRestartLevelButton,
        Button newMainMenuButton)
    {
        ConfigureFull(newMoveCounterText, newTimerText, newLevelInfoText, newHintText, null, newHintButton, newTipsPanel, null, null, newCloseTipsButton, newLevelCompletePanel, newLevelCompleteTitleText, newFinalMovesText, newLevelCompleteGroup, newNextLevelButton, newRestartLevelButton, null, newMainMenuButton);
    }

    public void ConfigureFull(
        Text newMoveCounterText,
        Text newTimerText,
        Text newLevelInfoText,
        Text newHintText,
        Text newUndoText,
        Button newHintButton,
        GameObject newTipsPanel,
        Text newTipsTitleText,
        Text newTipsBodyText,
        Button newCloseTipsButton,
        GameObject newLevelCompletePanel,
        Text newLevelCompleteTitleText,
        Text newFinalMovesText,
        CanvasGroup newLevelCompleteGroup,
        Button newNextLevelButton,
        Button newRestartLevelButton,
        Button newLevelSelectButton,
        Button newMainMenuButton)
    {
        moveCounterText = newMoveCounterText;
        timerText = newTimerText;
        levelInfoText = newLevelInfoText;
        hintText = newHintText;
        undoText = newUndoText;
        hintButton = newHintButton;
        tipsPanel = newTipsPanel;
        tipsTitleText = newTipsTitleText;
        tipsBodyText = newTipsBodyText;
        closeTipsButton = newCloseTipsButton;
        levelCompletePanel = newLevelCompletePanel;
        levelCompleteTitleText = newLevelCompleteTitleText;
        finalMovesText = newFinalMovesText;
        levelCompleteGroup = newLevelCompleteGroup;
        nextLevelButton = newNextLevelButton;
        restartLevelButton = newRestartLevelButton;
        levelSelectButton = newLevelSelectButton;
        mainMenuButton = newMainMenuButton;

        if (closeTipsButton != null)
        {
            closeTipsButton.onClick.RemoveAllListeners();
            closeTipsButton.onClick.AddListener(() => AudioManager.EnsureExists().PlayButtonClick());
            closeTipsButton.onClick.AddListener(CloseTips);
        }

        ApplyCompactGameplayLayout();
        RefreshLanguage();
    }

    public void SetMoveCount(int moveCount)
    {
        currentMoveCount = moveCount;
        if (moveCounterText != null)
        {
            moveCounterText.text = LocalizationManager.Get("moves") + "  " + moveCount;
        }
    }

    public void SetTime(float elapsedSeconds)
    {
        currentTime = elapsedSeconds;
        if (timerText != null)
        {
            timerText.text = LocalizationManager.Get("time") + "  " + FormatTime(elapsedSeconds);
        }
    }

    public void SetLevelInfo(int levelNumber, int totalLevels, string levelName)
    {
        currentLevelNumber = levelNumber;
        currentTotalLevels = totalLevels;
        currentLevelName = levelName;

        if (levelInfoText != null)
        {
            levelInfoText.text = LocalizationManager.Get("level") + " " + levelNumber + " / " + totalLevels + "\n" + levelName;
        }
    }

    public void ResetHints()
    {
        SetHintMessage(LocalizationManager.Get("next_hint") + "\n" + LocalizationManager.Get("press") + " H");
    }

    public void AddHintStep(int stepNumber, int totalSteps, string step)
    {
        SetHintMessage(LocalizationManager.Get("next_hint") + ": " + step);
    }

    public void ShowNextHint(char move)
    {
        SetHintMessage(LocalizationManager.Get("next_hint") + ": " + LocalizationManager.MoveName(LevelDatabase.DirectionToInputChar(MoveToDirection(move))));
    }

    public void ShowOffPathHint()
    {
        SetHintMessage(LocalizationManager.Get("off_guided_path"));
    }

    public void SetHintMessage(string message)
    {
        if (hintText != null)
        {
            hintText.text = message;
        }
    }

    public void SetHintButtonEnabled(bool enabled)
    {
        if (hintButton != null)
        {
            hintButton.interactable = enabled;
        }
    }

    public void ShowTipsForLevel(LevelDefinition level)
    {
        if (tipsPanel == null)
        {
            return;
        }

        currentTipsLevel = level;
        RefreshTipsText();

        ShowTipsBriefly();
    }

    public void SetHintButtonListener(UnityAction action)
    {
        SetButtonListener(hintButton, action);
    }

    public void SetNextLevelButtonListener(UnityAction action)
    {
        SetButtonListener(nextLevelButton, action);
    }

    public void SetRestartButtonListener(UnityAction action)
    {
        SetButtonListener(restartLevelButton, action);
    }

    public void SetLevelSelectButtonListener(UnityAction action)
    {
        SetButtonListener(levelSelectButton, action);
    }

    public void SetMainMenuButtonListener(UnityAction action)
    {
        SetButtonListener(mainMenuButton, action);
    }

    public void ShowLevelComplete(int moveCount)
    {
        ShowLevelComplete(moveCount, "00:00", 1, 1, false, 1, 0, "00:00");
    }

    public void ShowLevelComplete(int moveCount, string finalTime, int levelNumber, int totalLevels, bool hasNextLevel)
    {
        ShowLevelComplete(moveCount, finalTime, levelNumber, totalLevels, hasNextLevel, 1, 0, "00:00");
    }

    public void ShowLevelComplete(int moveCount, string finalTime, int levelNumber, int totalLevels, bool hasNextLevel, int stars, int bestMoves, string bestTime)
    {
        if (levelCompleteTitleText != null)
        {
            levelCompleteTitleText.text = hasNextLevel ? LocalizationManager.Get("level_complete") : LocalizationManager.Get("game_complete");
        }

        if (finalMovesText != null)
        {
            string starLine = LocalizationManager.Get("stars") + ": " + new string('*', Mathf.Clamp(stars, 1, 3));
            if (stars == 3)
            {
                starLine += "  " + LocalizationManager.Get("perfect");
            }

            finalMovesText.text =
                LocalizationManager.Get("level") + " " + levelNumber + " / " + totalLevels + "\n" +
                LocalizationManager.Get("moves") + ": " + moveCount + "\n" +
                LocalizationManager.Get("time") + ": " + finalTime + "\n" +
                starLine + "\n" +
                LocalizationManager.Get("best_moves") + ": " + (bestMoves > 0 ? bestMoves.ToString() : "-") + "   " +
                LocalizationManager.Get("best_time") + ": " + bestTime;
        }

        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(hasNextLevel);
        }

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(true);
        }

        if (levelCompleteRoutine != null)
        {
            StopCoroutine(levelCompleteRoutine);
        }

        levelCompleteRoutine = StartCoroutine(FadeLevelComplete());
    }

    public void HideLevelComplete()
    {
        if (levelCompleteRoutine != null)
        {
            StopCoroutine(levelCompleteRoutine);
            levelCompleteRoutine = null;
        }

        if (levelCompleteGroup != null)
        {
            levelCompleteGroup.alpha = 0f;
        }

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }
    }

    public void CloseTips()
    {
        if (tipsRoutine != null)
        {
            StopCoroutine(tipsRoutine);
            tipsRoutine = null;
        }

        if (tipsPanel != null)
        {
            tipsPanel.SetActive(false);
        }
    }

    public void ShowTipsBriefly()
    {
        if (tipsPanel == null)
        {
            return;
        }

        tipsPanel.SetActive(true);

        if (tipsRoutine != null)
        {
            StopCoroutine(tipsRoutine);
        }

        tipsRoutine = StartCoroutine(HideTipsAfterDelay());
    }

    private void RefreshLanguage()
    {
        SetMoveCount(currentMoveCount);
        SetTime(currentTime);
        SetLevelInfo(currentLevelNumber, currentTotalLevels, currentLevelName);

        if (undoText != null)
        {
            undoText.text = LocalizationManager.Get("undo");
        }

        RefreshTipsText();
    }

    private void RefreshTipsText()
    {
        if (tipsTitleText != null)
        {
            tipsTitleText.text = LocalizationManager.Get("tips_title");
        }

        if (tipsBodyText != null)
        {
            List<string> lines = new List<string> { LocalizationManager.Get("tips_basic") };
            if (currentTipsLevel != null && currentTipsLevel.MechanicTipKeys != null)
            {
                foreach (string key in currentTipsLevel.MechanicTipKeys)
                {
                    lines.Add(LocalizationManager.Get(key));
                }
            }

            tipsBodyText.text = string.Join("\n", lines);
        }
    }

    private void SetButtonListener(Button button, UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => AudioManager.EnsureExists().PlayButtonClick());
        button.onClick.AddListener(action);
    }

    private IEnumerator HideTipsAfterDelay()
    {
        yield return new WaitForSecondsRealtime(4f);
        CloseTips();
    }

    private void ApplyCompactGameplayLayout()
    {
        ApplyTextPanelLayout(moveCounterText, new Vector2(32f, -24f), new Vector2(220f, 56f), new Vector2(198f, 42f), 25);
        ApplyTextPanelLayout(timerText, new Vector2(-32f, -24f), new Vector2(220f, 56f), new Vector2(198f, 42f), 25);
        ApplyTextPanelLayout(levelInfoText, new Vector2(-32f, -92f), new Vector2(300f, 70f), new Vector2(274f, 56f), 20);
        ApplyTextPanelLayout(undoText, new Vector2(32f, 26f), new Vector2(168f, 38f), new Vector2(148f, 30f), 18);

        RectTransform hintPanelRect = GetParentRect(hintButton != null ? hintButton.transform : hintText != null ? hintText.transform : null);
        if (hintPanelRect != null)
        {
            hintPanelRect.anchoredPosition = new Vector2(-24f, -8f);
            hintPanelRect.sizeDelta = new Vector2(306f, 208f);
        }

        if (hintButton != null)
        {
            RectTransform buttonRect = hintButton.GetComponent<RectTransform>();
            if (buttonRect != null)
            {
                buttonRect.anchoredPosition = new Vector2(0f, 52f);
                buttonRect.sizeDelta = new Vector2(210f, 40f);
            }
        }

        if (hintText != null)
        {
            RectTransform hintTextRect = hintText.GetComponent<RectTransform>();
            if (hintTextRect != null)
            {
                hintTextRect.anchoredPosition = new Vector2(0f, -26f);
                hintTextRect.sizeDelta = new Vector2(252f, 96f);
            }

            hintText.fontSize = Mathf.Min(hintText.fontSize, 18);
        }

        if (tipsPanel != null)
        {
            RectTransform tipsRect = tipsPanel.GetComponent<RectTransform>();
            if (tipsRect != null)
            {
                tipsRect.anchoredPosition = new Vector2(0f, -12f);
                tipsRect.sizeDelta = new Vector2(620f, 136f);
            }
        }

        ApplyTextLayout(tipsTitleText, new Vector2(0f, 38f), new Vector2(500f, 32f), 22);
        ApplyTextLayout(tipsBodyText, new Vector2(0f, 2f), new Vector2(560f, 54f), 16);

        if (closeTipsButton != null)
        {
            RectTransform closeRect = closeTipsButton.GetComponent<RectTransform>();
            if (closeRect != null)
            {
                closeRect.anchoredPosition = new Vector2(0f, -44f);
                closeRect.sizeDelta = new Vector2(144f, 32f);
            }
        }
    }

    private void ApplyTextPanelLayout(Text text, Vector2 panelPosition, Vector2 panelSize, Vector2 textSize, int maxFontSize)
    {
        if (text == null)
        {
            return;
        }

        RectTransform panelRect = GetParentRect(text.transform);
        if (panelRect != null)
        {
            panelRect.anchoredPosition = panelPosition;
            panelRect.sizeDelta = panelSize;
        }

        ApplyTextLayout(text, Vector2.zero, textSize, maxFontSize);
    }

    private void ApplyTextLayout(Text text, Vector2 anchoredPosition, Vector2 size, int maxFontSize)
    {
        if (text == null)
        {
            return;
        }

        RectTransform rect = text.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        text.fontSize = Mathf.Min(text.fontSize, maxFontSize);
    }

    private RectTransform GetParentRect(Transform child)
    {
        if (child == null || child.parent == null)
        {
            return null;
        }

        return child.parent.GetComponent<RectTransform>();
    }

    private IEnumerator FadeLevelComplete()
    {
        if (levelCompleteGroup == null)
        {
            yield break;
        }

        levelCompleteGroup.alpha = 0f;
        float elapsed = 0f;

        while (elapsed < 0.28f)
        {
            elapsed += Time.unscaledDeltaTime;
            levelCompleteGroup.alpha = Mathf.Clamp01(elapsed / 0.28f);
            yield return null;
        }

        levelCompleteGroup.alpha = 1f;
    }

    private string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(seconds);
        int minutes = totalSeconds / 60;
        int remainingSeconds = totalSeconds % 60;
        return minutes.ToString("00") + ":" + remainingSeconds.ToString("00");
    }

    private Vector2Int MoveToDirection(char move)
    {
        switch (move)
        {
            case 'U':
                return Vector2Int.up;
            case 'D':
                return Vector2Int.down;
            case 'L':
                return Vector2Int.left;
            default:
                return Vector2Int.right;
        }
    }
}
