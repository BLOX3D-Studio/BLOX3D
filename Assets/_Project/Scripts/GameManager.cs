using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BlockController blockController;
    [SerializeField] private GameUIManager gameUIManager;
    [SerializeField] private SimpleWinEffect winEffect;
    [SerializeField] private PlayerFeedback playerFeedback;
    [SerializeField] private VisualHintIndicator visualHintIndicator;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private LevelVisualFrameManager levelVisualFrame;

    [Header("Levels")]
    [SerializeField] private LevelDefinition[] levels;

    [Header("Legacy UI Fallback")]
    [SerializeField] private Text moveCounterText;
    [SerializeField] private Text levelCompleteText;

    [Header("Restart")]
    [SerializeField] private float restartDelay = 0.35f;

    private readonly Dictionary<Vector2Int, Tile> tilesByGridPosition = new Dictionary<Vector2Int, Tile>();
    private readonly Stack<UndoSnapshot> undoStack = new Stack<UndoSnapshot>();
    private readonly List<GuidedState> guidedStates = new List<GuidedState>();

    private LevelDefinition currentLevel;
    private BridgeTile[] currentBridges = new BridgeTile[0];
    private ButtonTile[] currentButtons = new ButtonTile[0];
    private TeleportTile[] currentTeleports = new TeleportTile[0];
    private FragileTile[] currentFragiles = new FragileTile[0];
    private Vector3 startPosition;
    private Quaternion startRotation;
    private Vector2Int startGridPosition;
    private BlockController.BlockOrientation startOrientation;
    private int currentLevelIndex;
    private int moveCount;
    private float elapsedTime;
    private bool levelComplete;
    private bool restarting;
    private bool undoSnapshotQueued;

    public bool IsLevelComplete => levelComplete;
    public bool CanPlayerMove => !levelComplete && !restarting && !PauseMenuUI.IsPaused;

    private void Awake()
    {
        if (blockController == null)
        {
            blockController = FindObjectOfType<BlockController>();
        }

        if (gameUIManager == null)
        {
            gameUIManager = FindObjectOfType<GameUIManager>();
        }

        if (winEffect == null)
        {
            winEffect = FindObjectOfType<SimpleWinEffect>();
        }

        if (visualHintIndicator == null)
        {
            visualHintIndicator = FindObjectOfType<VisualHintIndicator>();
        }

        if (playerFeedback == null && blockController != null)
        {
            playerFeedback = blockController.GetComponent<PlayerFeedback>();
        }

        if (cameraFollow == null && Camera.main != null)
        {
            cameraFollow = Camera.main.GetComponent<CameraFollow>();
        }

        if (levelVisualFrame == null)
        {
            levelVisualFrame = FindObjectOfType<LevelVisualFrameManager>();
        }
    }

    private void Start()
    {
        AudioManager.EnsureExists().PlayMusic();
        CacheLevels();
        HookUIButtons();

        if (levels.Length > 0)
        {
            LoadLevel(SceneLoader.RequestedLevelIndex);
        }
        else
        {
            SaveStartState();
            BuildTileLookupFromActiveTiles();
            HideLevelComplete();
            UpdateMoveCounter();
            UpdateTimer();
        }
    }

    private void Update()
    {
        if (WasRestartPressed() && !PauseMenuUI.IsPaused)
        {
            RestartLevel();
        }

        if (WasUndoPressed() && CanPlayerMove)
        {
            UndoLastMove();
        }

        if (WasHintPressed() && !PauseMenuUI.IsPaused)
        {
            RevealNextHint();
        }

        if (!levelComplete && !restarting && !PauseMenuUI.IsPaused)
        {
            elapsedTime += Time.deltaTime;
            UpdateTimer();
        }
    }

    public void Configure(BlockController newBlockController, Text newMoveCounterText, Text newLevelCompleteText)
    {
        blockController = newBlockController;
        moveCounterText = newMoveCounterText;
        levelCompleteText = newLevelCompleteText;
    }

    public void Configure(BlockController newBlockController, GameUIManager newGameUIManager, SimpleWinEffect newWinEffect)
    {
        blockController = newBlockController;
        gameUIManager = newGameUIManager;
        winEffect = newWinEffect;

        if (blockController != null)
        {
            playerFeedback = blockController.GetComponent<PlayerFeedback>();
        }
    }

    public void ConfigureLevels(LevelDefinition[] newLevels)
    {
        levels = newLevels;
    }

    public void ConfigureVisualHint(VisualHintIndicator newVisualHintIndicator)
    {
        visualHintIndicator = newVisualHintIndicator;
    }

    public void ConfigureLevelVisualFrame(LevelVisualFrameManager newLevelVisualFrame)
    {
        levelVisualFrame = newLevelVisualFrame;
    }

    public void CaptureUndoState(BlockController block)
    {
        if (!CanPlayerMove || block == null || undoSnapshotQueued)
        {
            return;
        }

        undoStack.Push(CreateUndoSnapshot(block));
        undoSnapshotQueued = true;
    }

    public void RegisterMove()
    {
        RegisterMove(Vector2Int.zero);
    }

    public void RegisterMove(Vector2Int direction)
    {
        undoSnapshotQueued = false;

        if (levelComplete || restarting)
        {
            return;
        }

        moveCount++;
        UpdateMoveCounter();
    }

    public void CheckBlockState(BlockController block)
    {
        if (block == null || levelComplete || restarting)
        {
            return;
        }

        if (!IsBlockFullyOnPlatform(block))
        {
            FallAndRestart();
            return;
        }

        if (BreaksFragileTile(block))
        {
            FallAndRestart();
            return;
        }

        ProcessButtons(block);
        BuildTileLookupForCurrentLevel();

        if (ProcessTeleport(block))
        {
            BuildTileLookupForCurrentLevel();
            if (!IsBlockFullyOnPlatform(block))
            {
                FallAndRestart();
                return;
            }
        }

        if (IsBlockOnGoal(block))
        {
            CompleteLevel(block.transform.position);
        }
    }

    public void RestartLevel()
    {
        RestartLevel(true);
    }

    public void RestartLevel(bool playSound)
    {
        StopAllCoroutines();

        restarting = false;
        levelComplete = false;
        moveCount = 0;
        elapsedTime = 0f;
        undoSnapshotQueued = false;
        undoStack.Clear();
        Time.timeScale = 1f;

        if (playSound)
        {
            AudioManager.EnsureExists().PlayFallSound();
        }

        ResetMechanics();

        if (blockController != null)
        {
            blockController.ResetBlock(startPosition, startRotation, startGridPosition, startOrientation);
        }

        BuildTileLookupForCurrentLevel();
        HideLevelComplete();
        ResetHints();
        UpdateMoveCounter();
        UpdateTimer();
        UpdateLevelLabel();
    }

    public void LoadNextLevel()
    {
        if (levels.Length == 0)
        {
            RestartLevel();
            return;
        }

        if (currentLevelIndex >= levels.Length - 1)
        {
            RestartLevel();
            return;
        }

        LoadLevel(currentLevelIndex + 1);
    }

    public void RevealNextHint()
    {
        AudioManager.EnsureExists().PlayHintSound();

        if (currentLevel == null || string.IsNullOrEmpty(currentLevel.SolutionMoves) || blockController == null)
        {
            gameUIManager?.SetHintMessage(LocalizationManager.Get("no_hint"));
            return;
        }

        int pathIndex = FindGuidedStateIndex(blockController.CurrentGridPosition, blockController.CurrentOrientation, GetCurrentMechanicStateKey());
        if (pathIndex < 0)
        {
            gameUIManager?.ShowOffPathHint();
            visualHintIndicator?.Hide();
            return;
        }

        if (pathIndex >= currentLevel.SolutionMoves.Length)
        {
            gameUIManager?.SetHintMessage(LocalizationManager.Get("route_done"));
            visualHintIndicator?.Hide();
            return;
        }

        char move = currentLevel.SolutionMoves[pathIndex];
        gameUIManager?.ShowNextHint(move);
        visualHintIndicator?.Show(blockController.transform.position, MoveToDirection(move));
    }

    public void UndoLastMove()
    {
        if (undoStack.Count == 0 || blockController == null)
        {
            return;
        }

        UndoSnapshot snapshot = undoStack.Pop();
        moveCount = snapshot.MoveCount;
        elapsedTime = snapshot.ElapsedTime;
        RestoreMechanicSnapshot(snapshot);
        blockController.SetLogicalState(snapshot.GridPosition, snapshot.Orientation);
        BuildTileLookupForCurrentLevel();
        UpdateMoveCounter();
        UpdateTimer();
        ResetHints();
    }

    private void LoadLevel(int levelIndex)
    {
        currentLevelIndex = Mathf.Clamp(levelIndex, 0, levels.Length - 1);

        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i] != null)
            {
                levels[i].gameObject.SetActive(i == currentLevelIndex);
            }
        }

        currentLevel = levels[currentLevelIndex];
        moveCount = 0;
        elapsedTime = 0f;
        levelComplete = false;
        restarting = false;
        undoSnapshotQueued = false;
        undoStack.Clear();
        SaveManager.SetLastPlayedLevel(currentLevelIndex);

        CacheCurrentMechanics();
        ResetMechanics();

        if (blockController != null && currentLevel != null)
        {
            blockController.Configure(this, currentLevel.StartGridPosition, currentLevel.StartOrientation, 0.1f);
        }

        SaveStartState();
        BuildTileLookupForCurrentLevel();
        BuildGuidedStates();
        LevelVisualFrameManager.VisualFrameBounds frameBounds;
        bool hasFrameBounds = false;
        if (levelVisualFrame != null)
        {
            hasFrameBounds = levelVisualFrame.FitToLevel(currentLevel, out frameBounds);
        }
        else
        {
            hasFrameBounds = LevelVisualFrameManager.TryCalculateBounds(currentLevel, out frameBounds);
        }

        if (cameraFollow != null)
        {
            if (hasFrameBounds)
            {
                cameraFollow.ConfigureLevelFrame(frameBounds);
            }
            else
            {
                cameraFollow.ConfigureLevelBounds(currentLevel);
            }
        }

        HideLevelComplete();
        ResetHints();
        UpdateMoveCounter();
        UpdateTimer();
        UpdateLevelLabel();
        gameUIManager?.ShowTipsForLevel(currentLevel);
    }

    private void CacheLevels()
    {
        if (levels == null || levels.Length == 0)
        {
            levels = FindObjectsOfType<LevelDefinition>(true);
        }

        Array.Sort(levels, (a, b) => a.LevelNumber.CompareTo(b.LevelNumber));
    }

    private void CacheCurrentMechanics()
    {
        if (currentLevel == null)
        {
            currentBridges = new BridgeTile[0];
            currentButtons = new ButtonTile[0];
            currentTeleports = new TeleportTile[0];
            currentFragiles = new FragileTile[0];
            return;
        }

        currentBridges = currentLevel.GetComponentsInChildren<BridgeTile>(true);
        currentButtons = currentLevel.GetComponentsInChildren<ButtonTile>(true);
        currentTeleports = currentLevel.GetComponentsInChildren<TeleportTile>(true);
        currentFragiles = currentLevel.GetComponentsInChildren<FragileTile>(true);
    }

    private void HookUIButtons()
    {
        if (gameUIManager == null)
        {
            return;
        }

        gameUIManager.SetHintButtonListener(RevealNextHint);
        gameUIManager.SetNextLevelButtonListener(LoadNextLevel);
        gameUIManager.SetRestartButtonListener(() => RestartLevel());
        gameUIManager.SetMainMenuButtonListener(LoadMainMenu);
        gameUIManager.SetLevelSelectButtonListener(LoadLevelSelect);
    }

    private void SaveStartState()
    {
        if (blockController == null)
        {
            return;
        }

        startPosition = blockController.transform.position;
        startRotation = blockController.transform.rotation;
        startGridPosition = blockController.CurrentGridPosition;
        startOrientation = blockController.CurrentOrientation;
    }

    private void BuildTileLookupForCurrentLevel()
    {
        tilesByGridPosition.Clear();

        if (currentLevel == null)
        {
            BuildTileLookupFromActiveTiles();
            return;
        }

        Tile[] tiles = currentLevel.GetComponentsInChildren<Tile>(true);
        foreach (Tile tile in tiles)
        {
            if (tile != null && tile.IsActive)
            {
                tilesByGridPosition[tile.GridPosition] = tile;
            }
        }
    }

    private void BuildTileLookupFromActiveTiles()
    {
        tilesByGridPosition.Clear();

        Tile[] tiles = FindObjectsOfType<Tile>();
        foreach (Tile tile in tiles)
        {
            if (tile != null && tile.IsActive)
            {
                tilesByGridPosition[tile.GridPosition] = tile;
            }
        }
    }

    private void ResetMechanics()
    {
        foreach (BridgeTile bridge in currentBridges)
        {
            if (bridge != null)
            {
                bridge.ResetBridge();
            }
        }

        foreach (ButtonTile button in currentButtons)
        {
            if (button != null)
            {
                button.ResetButton();
            }
        }

        foreach (FragileTile fragile in currentFragiles)
        {
            if (fragile != null)
            {
                fragile.ResetFragile();
            }
        }
    }

    private bool IsBlockFullyOnPlatform(BlockController block)
    {
        Vector2Int[] occupiedPositions = block.GetOccupiedGridPositions();
        foreach (Vector2Int position in occupiedPositions)
        {
            if (!tilesByGridPosition.ContainsKey(position))
            {
                return false;
            }
        }

        return true;
    }

    private bool BreaksFragileTile(BlockController block)
    {
        foreach (Vector2Int position in block.GetOccupiedGridPositions())
        {
            foreach (FragileTile fragile in currentFragiles)
            {
                if (fragile == null)
                {
                    continue;
                }

                Tile tile = fragile.GetComponent<Tile>();
                if (tile != null && tile.GridPosition == position && fragile.ShouldBreak(block))
                {
                    fragile.BreakTile();
                    return true;
                }
            }
        }

        return false;
    }

    private void ProcessButtons(BlockController block)
    {
        foreach (ButtonTile button in currentButtons)
        {
            if (button == null || button.IsPressed || !button.CanActivate(block))
            {
                continue;
            }

            Tile tile = button.GetComponent<Tile>();
            if (tile == null)
            {
                continue;
            }

            foreach (Vector2Int position in block.GetOccupiedGridPositions())
            {
                if (position == tile.GridPosition)
                {
                    button.Activate();
                    OpenBridgeGroup(button.GroupId);
                    return;
                }
            }
        }
    }

    private void OpenBridgeGroup(int groupId)
    {
        foreach (BridgeTile bridge in currentBridges)
        {
            if (bridge != null && bridge.GroupId == groupId)
            {
                bridge.SetOpen(true);
            }
        }
    }

    private bool ProcessTeleport(BlockController block)
    {
        if (block == null || !block.IsStanding())
        {
            return false;
        }

        foreach (TeleportTile teleport in currentTeleports)
        {
            if (teleport == null)
            {
                continue;
            }

            Tile tile = teleport.GetComponent<Tile>();
            if (tile != null && tile.GridPosition == block.CurrentGridPosition)
            {
                block.SetLogicalState(teleport.TargetGridPosition, block.CurrentOrientation);
                AudioManager.EnsureExists().PlayTeleportSound();
                return true;
            }
        }

        return false;
    }

    private bool IsBlockOnGoal(BlockController block)
    {
        if (!block.IsStanding())
        {
            return false;
        }

        if (!tilesByGridPosition.TryGetValue(block.CurrentGridPosition, out Tile tile))
        {
            return false;
        }

        return tile.Type == TileType.Goal;
    }

    private void CompleteLevel(Vector3 blockPosition)
    {
        levelComplete = true;
        AudioManager.EnsureExists().PlayWinSound();

        if (playerFeedback != null)
        {
            playerFeedback.PlayWinFeedback();
        }

        int stars = CalculateStars();
        SaveManager.SaveLevelResult(currentLevelIndex, moveCount, elapsedTime, stars);

        bool hasNextLevel = levels.Length > 0 && currentLevelIndex < levels.Length - 1;
        if (hasNextLevel)
        {
            int previousUnlocked = SaveManager.GetUnlockedLevelIndex();
            SaveManager.UnlockThroughLevel(currentLevelIndex + 1);
            if (SaveManager.GetUnlockedLevelIndex() > previousUnlocked)
            {
                AudioManager.EnsureExists().PlayLevelUnlockSound();
            }
        }

        if (gameUIManager != null)
        {
            int bestMoves = SaveManager.GetBestMoves(currentLevelIndex);
            float bestTime = SaveManager.GetBestTime(currentLevelIndex);
            gameUIManager.ShowLevelComplete(moveCount, FormatTime(elapsedTime), currentLevelIndex + 1, levels.Length, hasNextLevel, stars, bestMoves, FormatTime(bestTime));
        }

        if (levelCompleteText != null)
        {
            levelCompleteText.gameObject.SetActive(true);
        }

        if (winEffect != null)
        {
            winEffect.Play(blockPosition + Vector3.up * 0.7f);
        }
    }

    private void FallAndRestart()
    {
        AudioManager.EnsureExists().PlayFallSound();

        if (playerFeedback != null)
        {
            playerFeedback.PlayFallFeedback();
        }

        StartCoroutine(RestartAfterDelay());
    }

    private IEnumerator RestartAfterDelay()
    {
        restarting = true;
        yield return new WaitForSeconds(restartDelay);
        RestartLevel(false);
    }

    private int CalculateStars()
    {
        int parMoves = currentLevel != null && currentLevel.ParMoves > 0 ? currentLevel.ParMoves : moveCount;
        if (moveCount <= parMoves)
        {
            return 3;
        }

        if (moveCount <= Mathf.CeilToInt(parMoves * 1.35f))
        {
            return 2;
        }

        return 1;
    }

    private void BuildGuidedStates()
    {
        guidedStates.Clear();
        if (currentLevel == null)
        {
            return;
        }

        Dictionary<Vector2Int, TeleportTile> teleports = new Dictionary<Vector2Int, TeleportTile>();
        Dictionary<Vector2Int, ButtonTile> buttons = new Dictionary<Vector2Int, ButtonTile>();
        foreach (TeleportTile teleport in currentTeleports)
        {
            if (teleport == null)
            {
                continue;
            }

            Tile tile = teleport.GetComponent<Tile>();
            if (tile != null)
            {
                teleports[tile.GridPosition] = teleport;
            }
        }

        foreach (ButtonTile button in currentButtons)
        {
            if (button == null)
            {
                continue;
            }

            Tile tile = button.GetComponent<Tile>();
            if (tile != null)
            {
                buttons[tile.GridPosition] = button;
            }
        }

        HashSet<int> openBridgeGroups = new HashSet<int>();
        HashSet<int> pressedButtonGroups = new HashSet<int>();
        HashSet<string> brokenFragilePositions = new HashSet<string>();
        BlockSnapshot state = new BlockSnapshot(currentLevel.StartGridPosition, currentLevel.StartOrientation);
        guidedStates.Add(new GuidedState(state, BuildMechanicStateKey(openBridgeGroups, pressedButtonGroups, brokenFragilePositions)));

        for (int i = 0; i < currentLevel.SolutionMoves.Length; i++)
        {
            state = LevelDatabase.StepState(state, currentLevel.SolutionMoves[i]);

            foreach (Vector2Int occupied in LevelDatabase.GetOccupiedPositions(state))
            {
                if (!buttons.TryGetValue(occupied, out ButtonTile button) || !button.CanActivateForOrientation(state.Orientation))
                {
                    continue;
                }

                pressedButtonGroups.Add(button.GroupId);
                openBridgeGroups.Add(button.GroupId);
            }

            if (state.Orientation == BlockController.BlockOrientation.Standing && teleports.TryGetValue(state.GridPosition, out TeleportTile teleport))
            {
                state = new BlockSnapshot(teleport.TargetGridPosition, state.Orientation);
            }

            guidedStates.Add(new GuidedState(state, BuildMechanicStateKey(openBridgeGroups, pressedButtonGroups, brokenFragilePositions)));
        }
    }

    private int FindGuidedStateIndex(Vector2Int gridPosition, BlockController.BlockOrientation orientation, string mechanicStateKey)
    {
        if (moveCount >= 0 && moveCount < guidedStates.Count &&
            guidedStates[moveCount].Snapshot.GridPosition == gridPosition &&
            guidedStates[moveCount].Snapshot.Orientation == orientation &&
            guidedStates[moveCount].MechanicStateKey == mechanicStateKey)
        {
            return moveCount;
        }

        for (int i = 0; i < guidedStates.Count; i++)
        {
            if (guidedStates[i].Snapshot.GridPosition == gridPosition &&
                guidedStates[i].Snapshot.Orientation == orientation &&
                guidedStates[i].MechanicStateKey == mechanicStateKey)
            {
                return i;
            }
        }

        return -1;
    }

    private string GetCurrentMechanicStateKey()
    {
        HashSet<int> openBridgeGroups = new HashSet<int>();
        foreach (BridgeTile bridge in currentBridges)
        {
            if (bridge != null && bridge.IsOpen)
            {
                openBridgeGroups.Add(bridge.GroupId);
            }
        }

        HashSet<int> pressedButtonGroups = new HashSet<int>();
        foreach (ButtonTile button in currentButtons)
        {
            if (button != null && button.IsPressed)
            {
                pressedButtonGroups.Add(button.GroupId);
            }
        }

        HashSet<string> brokenFragilePositions = new HashSet<string>();
        foreach (FragileTile fragile in currentFragiles)
        {
            if (fragile == null || !fragile.IsBroken)
            {
                continue;
            }

            Tile tile = fragile.GetComponent<Tile>();
            if (tile != null)
            {
                brokenFragilePositions.Add(tile.GridPosition.x + "," + tile.GridPosition.y);
            }
        }

        return BuildMechanicStateKey(openBridgeGroups, pressedButtonGroups, brokenFragilePositions);
    }

    private string BuildMechanicStateKey(HashSet<int> openBridgeGroups, HashSet<int> pressedButtonGroups, HashSet<string> brokenFragilePositions)
    {
        List<int> bridges = new List<int>(openBridgeGroups);
        List<int> buttons = new List<int>(pressedButtonGroups);
        List<string> fragiles = new List<string>(brokenFragilePositions);

        bridges.Sort();
        buttons.Sort();
        fragiles.Sort();

        return "B:" + string.Join(",", bridges) + "|P:" + string.Join(",", buttons) + "|F:" + string.Join(",", fragiles);
    }

    private UndoSnapshot CreateUndoSnapshot(BlockController block)
    {
        UndoSnapshot snapshot = new UndoSnapshot
        {
            GridPosition = block.CurrentGridPosition,
            Orientation = block.CurrentOrientation,
            MoveCount = moveCount,
            ElapsedTime = elapsedTime,
            BridgeOpenStates = new bool[currentBridges.Length],
            ButtonPressedStates = new bool[currentButtons.Length],
            FragileBrokenStates = new bool[currentFragiles.Length]
        };

        for (int i = 0; i < currentBridges.Length; i++)
        {
            snapshot.BridgeOpenStates[i] = currentBridges[i] != null && currentBridges[i].IsOpen;
        }

        for (int i = 0; i < currentButtons.Length; i++)
        {
            snapshot.ButtonPressedStates[i] = currentButtons[i] != null && currentButtons[i].IsPressed;
        }

        for (int i = 0; i < currentFragiles.Length; i++)
        {
            snapshot.FragileBrokenStates[i] = currentFragiles[i] != null && currentFragiles[i].IsBroken;
        }

        return snapshot;
    }

    private void RestoreMechanicSnapshot(UndoSnapshot snapshot)
    {
        for (int i = 0; i < currentBridges.Length && i < snapshot.BridgeOpenStates.Length; i++)
        {
            if (currentBridges[i] != null)
            {
                currentBridges[i].Configure(currentBridges[i].GroupId, snapshot.BridgeOpenStates[i]);
            }
        }

        for (int i = 0; i < currentButtons.Length && i < snapshot.ButtonPressedStates.Length; i++)
        {
            if (currentButtons[i] != null)
            {
                currentButtons[i].ResetButton();
                if (snapshot.ButtonPressedStates[i])
                {
                    currentButtons[i].Activate();
                }
            }
        }

        for (int i = 0; i < currentFragiles.Length && i < snapshot.FragileBrokenStates.Length; i++)
        {
            if (currentFragiles[i] != null)
            {
                currentFragiles[i].ResetFragile();
                if (snapshot.FragileBrokenStates[i])
                {
                    currentFragiles[i].BreakTile();
                }
            }
        }
    }

    private void UpdateMoveCounter()
    {
        if (gameUIManager != null)
        {
            gameUIManager.SetMoveCount(moveCount);
        }

        if (moveCounterText != null)
        {
            moveCounterText.text = LocalizationManager.Get("moves") + ": " + moveCount;
        }
    }

    private void UpdateTimer()
    {
        if (gameUIManager != null)
        {
            gameUIManager.SetTime(elapsedTime);
        }
    }

    private void UpdateLevelLabel()
    {
        if (gameUIManager != null && currentLevel != null)
        {
            gameUIManager.SetLevelInfo(currentLevel.LevelNumber, levels.Length, currentLevel.LevelName);
        }
    }

    private void ResetHints()
    {
        if (gameUIManager != null)
        {
            gameUIManager.ResetHints();
            gameUIManager.SetHintButtonEnabled(currentLevel != null && !string.IsNullOrEmpty(currentLevel.SolutionMoves));
        }

        visualHintIndicator?.Hide();
    }

    private void HideLevelComplete()
    {
        if (gameUIManager != null)
        {
            gameUIManager.HideLevelComplete();
        }

        if (levelCompleteText != null)
        {
            levelCompleteText.gameObject.SetActive(false);
        }
    }

    private bool WasRestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.R))
        {
            return true;
        }
#endif

        return false;
    }

    private bool WasHintPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.hKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.H))
        {
            return true;
        }
#endif

        return false;
    }

    private bool WasUndoPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.zKey.wasPressedThisFrame)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Z))
        {
            return true;
        }
#endif

        return false;
    }

    private void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneLoader.MainMenuSceneName);
    }

    private void LoadLevelSelect()
    {
        SceneLoader.RequestOpenLevelSelectOnMainMenu();
        LoadMainMenu();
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

    private struct UndoSnapshot
    {
        public Vector2Int GridPosition;
        public BlockController.BlockOrientation Orientation;
        public int MoveCount;
        public float ElapsedTime;
        public bool[] BridgeOpenStates;
        public bool[] ButtonPressedStates;
        public bool[] FragileBrokenStates;
    }

    private struct GuidedState
    {
        public BlockSnapshot Snapshot;
        public string MechanicStateKey;

        public GuidedState(BlockSnapshot snapshot, string mechanicStateKey)
        {
            Snapshot = snapshot;
            MechanicStateKey = mechanicStateKey;
        }
    }
}
