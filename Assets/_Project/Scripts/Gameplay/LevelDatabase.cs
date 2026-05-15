using System.Collections.Generic;
using UnityEngine;

public static class LevelDatabase
{
    public const int LevelCount = 60;

    private const int MaxCoordinate = 13;
    private static readonly string[] TeachingSolutions =
    {
        "RRUUDD",
        "RRUURR",
        "RRUUDDRR",
        "RRUURDDL",
        "RRUUDDRRUU",
        "RURDLU",
        "RULDRURR",
        "RUULDDRR",
        "RUDRRUUR",
        "RUDRRUURDD"
    };

    private static readonly Vector2Int StartPosition = new Vector2Int(-3, -3);
    private static readonly string[] PuzzlePhrases =
    {
        "RUUR",
        "RURDLU",
        "RULDRU",
        "RUULDDRR",
        "RUURDD",
        "RUULDRRD",
        "RUDR"
    };

    private const string ButtonDetourPhrase = "RULLDR";

    public static LevelData[] CreateLevels()
    {
        LevelData[] levels = new LevelData[LevelCount];
        for (int i = 0; i < levels.Length; i++)
        {
            levels[i] = CreateLevel(i);
        }

        return levels;
    }

    public static bool ValidateAll(out string report)
    {
        LevelData[] levels = CreateLevels();
        List<string> errors = new List<string>();

        for (int i = 0; i < levels.Length; i++)
        {
            if (!ValidateLevel(levels[i], out string error))
            {
                errors.Add("Level " + (i + 1) + ": " + error);
                continue;
            }

            if (!LevelVisualFrameManager.ValidateFrameData(levels[i], out string visualFrameError))
            {
                errors.Add("Level " + (i + 1) + " visual frame: " + visualFrameError);
            }
        }

        if (errors.Count == 0)
        {
            report = "All BLOX3D levels have safe visual framing.\nAll BLOX3D levels validated successfully. Total levels: " + levels.Length;
            return true;
        }

        report = string.Join("\n", errors);
        return false;
    }

    public static bool ValidateLevel(LevelData level, out string error)
    {
        error = string.Empty;
        if (level == null)
        {
            error = "Level data is null.";
            return false;
        }

        if (string.IsNullOrEmpty(level.SolutionMoves))
        {
            error = "Solution moves are empty.";
            return false;
        }

        if (!ValidateSolutionShape(level, out error))
        {
            return false;
        }

        HashSet<Vector2Int> baseTiles = new HashSet<Vector2Int>(level.TilePositions);
        Dictionary<Vector2Int, SpecialTileData> specialByPosition = new Dictionary<Vector2Int, SpecialTileData>();
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            specialByPosition[special.Position] = special;
            baseTiles.Add(special.Position);
        }

        if (!baseTiles.Contains(level.StartPosition))
        {
            error = "Start position has no tile.";
            return false;
        }

        if (!baseTiles.Contains(level.GoalPosition))
        {
            error = "Goal position has no tile.";
            return false;
        }

        if (!ValidateBounds(level, out error))
        {
            return false;
        }

        if (!ValidateDifficultyProgression(level, out error))
        {
            return false;
        }

        HashSet<int> openBridgeGroups = new HashSet<int>();
        HashSet<int> pressedButtonGroups = new HashSet<int>();
        HashSet<string> brokenFragilePositions = new HashSet<string>();
        List<BlockSnapshot> pathStates = new List<BlockSnapshot>();
        List<string> replayStateKeys = new List<string>();
        BlockSnapshot state = new BlockSnapshot(level.StartPosition, level.StartOrientation);
        pathStates.Add(state);
        replayStateKeys.Add(GetReplayStateKey(state, openBridgeGroups, pressedButtonGroups, brokenFragilePositions));

        int firstButtonStep = -1;
        int firstBridgeStep = -1;
        bool bridgeOpened = false;
        bool teleportTriggered = false;

        if (!IsStateSupported(state, baseTiles, specialByPosition, openBridgeGroups, out error))
        {
            return false;
        }

        for (int i = 0; i < level.SolutionMoves.Length; i++)
        {
            state = StepState(state, level.SolutionMoves[i]);

            if (!IsStateSupported(state, baseTiles, specialByPosition, openBridgeGroups, out error))
            {
                error = "Move " + (i + 1) + " (" + level.SolutionMoves[i] + ") failed: " + error;
                return false;
            }

            if (firstBridgeStep < 0 && StateTouchesSpecial(state, specialByPosition, TileType.Bridge))
            {
                firstBridgeStep = i + 1;
            }

            if (ProcessButtons(state, specialByPosition, openBridgeGroups, pressedButtonGroups))
            {
                bridgeOpened = true;
                if (firstButtonStep < 0)
                {
                    firstButtonStep = i + 1;
                }
            }

            if (state.Orientation == BlockController.BlockOrientation.Standing &&
                specialByPosition.TryGetValue(state.GridPosition, out SpecialTileData special) &&
                special.Type == TileType.Teleport)
            {
                if (special.TargetPosition == state.GridPosition)
                {
                    error = "Teleport at " + state.GridPosition + " points to itself.";
                    return false;
                }

                BlockController.BlockOrientation previousOrientation = state.Orientation;
                state = new BlockSnapshot(special.TargetPosition, state.Orientation);
                teleportTriggered = true;
                if (state.Orientation != previousOrientation)
                {
                    error = "Teleport changed block orientation.";
                    return false;
                }

                if (!IsStateSupported(state, baseTiles, specialByPosition, openBridgeGroups, out error))
                {
                    error = "Teleport target failed on move " + (i + 1) + ": " + error;
                    return false;
                }
            }

            pathStates.Add(state);
            replayStateKeys.Add(GetReplayStateKey(state, openBridgeGroups, pressedButtonGroups, brokenFragilePositions));
        }

        if (replayStateKeys.Count != level.SolutionMoves.Length + 1)
        {
            error = "Solution replay state list could not be built. Suggestion: check hint replay generation.";
            return false;
        }

        if (state.Orientation != BlockController.BlockOrientation.Standing)
        {
            error = "Solution does not finish standing.";
            return false;
        }

        if (state.GridPosition != level.GoalPosition)
        {
            error = "Solution ends at " + state.GridPosition + " but goal is " + level.GoalPosition + ".";
            return false;
        }

        if (!ValidateBridgeDesign(level, baseTiles, specialByPosition, pathStates, firstButtonStep, firstBridgeStep, bridgeOpened, out error))
        {
            return false;
        }

        if (!ValidateTeleportDesign(level, baseTiles, specialByPosition, teleportTriggered, out error))
        {
            return false;
        }

        return true;
    }

    public static BlockSnapshot StepState(BlockSnapshot state, char step)
    {
        Vector2Int direction = StepToDirection(step);
        Vector2Int nextGridPosition = state.GridPosition;
        BlockController.BlockOrientation nextOrientation = state.Orientation;

        if (state.Orientation == BlockController.BlockOrientation.Standing)
        {
            if (direction.x > 0)
            {
                nextGridPosition += Vector2Int.right;
                nextOrientation = BlockController.BlockOrientation.LyingX;
            }
            else if (direction.x < 0)
            {
                nextGridPosition += Vector2Int.left * 2;
                nextOrientation = BlockController.BlockOrientation.LyingX;
            }
            else if (direction.y > 0)
            {
                nextGridPosition += Vector2Int.up;
                nextOrientation = BlockController.BlockOrientation.LyingZ;
            }
            else
            {
                nextGridPosition += Vector2Int.down * 2;
                nextOrientation = BlockController.BlockOrientation.LyingZ;
            }

            return new BlockSnapshot(nextGridPosition, nextOrientation);
        }

        if (state.Orientation == BlockController.BlockOrientation.LyingX)
        {
            if (direction.x > 0)
            {
                nextGridPosition += Vector2Int.right * 2;
                nextOrientation = BlockController.BlockOrientation.Standing;
            }
            else if (direction.x < 0)
            {
                nextGridPosition += Vector2Int.left;
                nextOrientation = BlockController.BlockOrientation.Standing;
            }
            else
            {
                nextGridPosition += direction;
            }

            return new BlockSnapshot(nextGridPosition, nextOrientation);
        }

        if (direction.y > 0)
        {
            nextGridPosition += Vector2Int.up * 2;
            nextOrientation = BlockController.BlockOrientation.Standing;
        }
        else if (direction.y < 0)
        {
            nextGridPosition += Vector2Int.down;
            nextOrientation = BlockController.BlockOrientation.Standing;
        }
        else
        {
            nextGridPosition += direction;
        }

        return new BlockSnapshot(nextGridPosition, nextOrientation);
    }

    public static Vector2Int[] GetOccupiedPositions(BlockSnapshot state)
    {
        if (state.Orientation == BlockController.BlockOrientation.Standing)
        {
            return new[] { state.GridPosition };
        }

        if (state.Orientation == BlockController.BlockOrientation.LyingX)
        {
            return new[] { state.GridPosition, state.GridPosition + Vector2Int.right };
        }

        return new[] { state.GridPosition, state.GridPosition + Vector2Int.up };
    }

    public static char DirectionToInputChar(Vector2Int direction)
    {
        if (direction == Vector2Int.up)
        {
            return 'W';
        }

        if (direction == Vector2Int.down)
        {
            return 'S';
        }

        if (direction == Vector2Int.left)
        {
            return 'A';
        }

        return 'D';
    }

    private static LevelData CreateLevel(int index)
    {
        if (index < TeachingSolutions.Length)
        {
            return CreateTeachingLevel(index);
        }

        bool usesBridge = index >= 10;
        bool usesTeleport = index >= 25;
        bool usesFragile = index >= 30;
        bool usesHeavyButton = index >= 34 && index % 2 == 0;

        LevelData level = new LevelData
        {
            LevelIndex = index,
            LevelName = GetLevelName(index),
            StartPosition = StartPosition,
            StartOrientation = BlockController.BlockOrientation.Standing,
            Difficulty = 1 + index / 10,
            ThemeIndex = index / 10
        };

        List<BlockSnapshot> pathStates = new List<BlockSnapshot>();
        BlockSnapshot state = new BlockSnapshot(level.StartPosition, level.StartOrientation);
        pathStates.Add(state);

        string solution = string.Empty;
        int phraseCursor = 0;
        int buttonStateIndex = -1;
        int firstBridgeStateIndex = -1;

        AppendGeneratedPhrase(index, phraseCursor++, ref solution, ref state, pathStates);

        if (usesTeleport && state.Orientation == BlockController.BlockOrientation.Standing)
        {
            Vector2Int entry = state.GridPosition;
            Vector2Int exit = FindTeleportExit(index, entry, pathStates);
            int pairId = index + 100;
            level.SpecialTiles.Add(new SpecialTileData(TileType.Teleport, entry) { TargetPosition = exit, GroupId = pairId });
            state = new BlockSnapshot(exit, state.Orientation);
            pathStates[pathStates.Count - 1] = state;
        }

        if (!usesBridge)
        {
            AppendGeneratedPhrase(index, phraseCursor++, ref solution, ref state, pathStates);
        }

        if (usesBridge)
        {
            string detour = ChooseDetourPhrase(index, state, pathStates);
            int detourStartStateIndex = pathStates.Count - 1;
            AppendMoves(detour, ref solution, ref state, pathStates);
            buttonStateIndex = detourStartStateIndex + 3;

            // The first states after this point become closed bridge tiles.
            // The side detour above opens them before the player reaches this gate.
            firstBridgeStateIndex = pathStates.Count;
            AppendMoves(ChooseFreshBridgePair(index, state, pathStates), ref solution, ref state, pathStates);
            phraseCursor++;
        }

        int targetPhraseCount = GetTargetPhraseCount(index);
        while (phraseCursor < targetPhraseCount)
        {
            if (usesBridge)
            {
                AppendGeneratedFreshPhrase(index, phraseCursor++, ref solution, ref state, pathStates);
            }
            else
            {
                AppendGeneratedPhrase(index, phraseCursor++, ref solution, ref state, pathStates);
            }
        }

        level.SolutionMoves = solution;
        level.GoalPosition = state.GridPosition;
        level.ParMoves = solution.Length;

        AddPathTiles(level, pathStates);
        AddMechanics(level, pathStates, usesBridge, usesFragile, usesHeavyButton, buttonStateIndex, firstBridgeStateIndex);
        AddDecorativeTiles(level, index);
        AddMechanicTips(level);

        return level;
    }

    private static LevelData CreateTeachingLevel(int index)
    {
        LevelData level = new LevelData
        {
            LevelIndex = index,
            LevelName = GetLevelName(index),
            StartPosition = StartPosition,
            StartOrientation = BlockController.BlockOrientation.Standing,
            Difficulty = 1,
            ThemeIndex = 0,
            SolutionMoves = TeachingSolutions[index]
        };

        List<BlockSnapshot> pathStates = new List<BlockSnapshot>();
        BlockSnapshot state = new BlockSnapshot(level.StartPosition, level.StartOrientation);
        pathStates.Add(state);

        for (int i = 0; i < level.SolutionMoves.Length; i++)
        {
            state = StepState(state, level.SolutionMoves[i]);
            pathStates.Add(state);
        }

        level.GoalPosition = state.GridPosition;
        level.ParMoves = level.SolutionMoves.Length;

        AddPathTiles(level, pathStates);
        AddDecorativeTiles(level, index);
        AddMechanicTips(level);
        return level;
    }

    private static int GetTargetPhraseCount(int index)
    {
        if (index < 15)
        {
            return 3;
        }

        if (index < 20)
        {
            return 4;
        }

        if (index < 25)
        {
            return 3;
        }

        if (index < 30)
        {
            return 5;
        }

        if (index < 40)
        {
            return 6;
        }

        if (index < 50)
        {
            return 7;
        }

        return 8;
    }

    private static void AppendGeneratedPhrase(int levelIndex, int phraseIndex, ref string solution, ref BlockSnapshot state, List<BlockSnapshot> pathStates)
    {
        string phrase = ChoosePuzzlePhrase(levelIndex, phraseIndex, state);
        AppendMoves(phrase, ref solution, ref state, pathStates);
    }

    private static void AppendGeneratedFreshPhrase(int levelIndex, int phraseIndex, ref string solution, ref BlockSnapshot state, List<BlockSnapshot> pathStates)
    {
        string phrase = ChooseFreshPuzzlePhrase(levelIndex, phraseIndex, state, pathStates);
        AppendMoves(phrase, ref solution, ref state, pathStates);
    }

    private static void AppendMoves(string moves, ref string solution, ref BlockSnapshot state, List<BlockSnapshot> pathStates)
    {
        for (int i = 0; i < moves.Length; i++)
        {
            solution += moves[i];
            state = StepState(state, moves[i]);
            pathStates.Add(state);
        }
    }

    private static string ChoosePuzzlePhrase(int levelIndex, int phraseIndex, BlockSnapshot startState)
    {
        int attempts = PuzzlePhrases.Length * 8;
        for (int i = 0; i < attempts; i++)
        {
            string pattern = PuzzlePhrases[(levelIndex + phraseIndex * 2 + i) % PuzzlePhrases.Length];
            int rotation = (levelIndex + phraseIndex + i) % 4;
            bool mirror = (levelIndex + phraseIndex + i) % 3 == 0;
            string candidate = TransformPattern(pattern, rotation, mirror);
            if (CanApplyPhrase(startState, candidate))
            {
                return candidate;
            }
        }

        return ChooseCenteringPair(startState);
    }

    private static string ChooseFreshPuzzlePhrase(int levelIndex, int phraseIndex, BlockSnapshot startState, List<BlockSnapshot> pathStates)
    {
        int attempts = PuzzlePhrases.Length * 8;
        for (int i = 0; i < attempts; i++)
        {
            string pattern = PuzzlePhrases[(levelIndex + phraseIndex * 2 + i) % PuzzlePhrases.Length];
            int rotation = (levelIndex + phraseIndex + i) % 4;
            bool mirror = (levelIndex + phraseIndex + i) % 3 == 0;
            string candidate = TransformPattern(pattern, rotation, mirror);
            if (CanApplyFreshPhrase(startState, candidate, pathStates))
            {
                return candidate;
            }
        }

        return ChooseFreshBridgePair(levelIndex + phraseIndex, startState, pathStates);
    }

    private static string ChooseDetourPhrase(int levelIndex, BlockSnapshot startState, List<BlockSnapshot> pathStates)
    {
        for (int i = 0; i < 8; i++)
        {
            int rotation = (levelIndex + i) % 4;
            bool mirror = i >= 4;
            string candidate = TransformPattern(ButtonDetourPhrase, rotation, mirror);
            if (CanApplyDetour(startState, candidate, pathStates))
            {
                return candidate;
            }
        }

        for (int i = 0; i < 8; i++)
        {
            int rotation = (levelIndex + i) % 4;
            bool mirror = i >= 4;
            string candidate = TransformPattern(ButtonDetourPhrase, rotation, mirror);
            if (CanApplyDetourWithFreshButton(startState, candidate, pathStates))
            {
                return candidate;
            }
        }

        return ButtonDetourPhrase;
    }

    private static string ChooseFreshBridgePair(int levelIndex, BlockSnapshot startState, List<BlockSnapshot> pathStates)
    {
        char[] directions = { 'R', 'U', 'L', 'D' };
        for (int i = 0; i < directions.Length; i++)
        {
            char direction = directions[(levelIndex + i) % directions.Length];
            string candidate = new string(direction, 2);
            if (CanApplyFreshPhrase(startState, candidate, pathStates))
            {
                return candidate;
            }
        }

        return ChooseCenteringPair(startState);
    }

    private static bool CanApplyPhrase(BlockSnapshot startState, string phrase)
    {
        BlockSnapshot testState = startState;
        for (int i = 0; i < phrase.Length; i++)
        {
            testState = StepState(testState, phrase[i]);
            foreach (Vector2Int position in GetOccupiedPositions(testState))
            {
                if (Mathf.Abs(position.x) > MaxCoordinate || Mathf.Abs(position.y) > MaxCoordinate)
                {
                    return false;
                }
            }
        }

        return testState.Orientation == BlockController.BlockOrientation.Standing;
    }

    private static bool CanApplyDetour(BlockSnapshot startState, string phrase, List<BlockSnapshot> pathStates)
    {
        if (!CanApplyPhrase(startState, phrase))
        {
            return false;
        }

        HashSet<Vector2Int> earlierPositions = BuildOccupiedPositionSet(pathStates);
        BlockSnapshot testState = startState;
        for (int i = 0; i < phrase.Length; i++)
        {
            testState = StepState(testState, phrase[i]);
            bool isFinalReturn = i == phrase.Length - 1 && testState.GridPosition == startState.GridPosition && testState.Orientation == startState.Orientation;

            if (i == 2 && testState.Orientation != BlockController.BlockOrientation.Standing)
            {
                return false;
            }

            foreach (Vector2Int occupied in GetOccupiedPositions(testState))
            {
                if (earlierPositions.Contains(occupied) && !isFinalReturn)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool CanApplyDetourWithFreshButton(BlockSnapshot startState, string phrase, List<BlockSnapshot> pathStates)
    {
        if (!CanApplyPhrase(startState, phrase))
        {
            return false;
        }

        HashSet<Vector2Int> earlierPositions = BuildOccupiedPositionSet(pathStates);
        BlockSnapshot testState = startState;
        for (int i = 0; i < phrase.Length; i++)
        {
            testState = StepState(testState, phrase[i]);
            if (i == 2)
            {
                if (testState.Orientation != BlockController.BlockOrientation.Standing)
                {
                    return false;
                }

                return !earlierPositions.Contains(testState.GridPosition);
            }
        }

        return false;
    }

    private static bool CanApplyFreshPhrase(BlockSnapshot startState, string phrase, List<BlockSnapshot> pathStates)
    {
        if (!CanApplyPhrase(startState, phrase))
        {
            return false;
        }

        HashSet<Vector2Int> earlierPositions = BuildOccupiedPositionSet(pathStates);
        BlockSnapshot testState = startState;
        for (int i = 0; i < phrase.Length; i++)
        {
            testState = StepState(testState, phrase[i]);
            foreach (Vector2Int occupied in GetOccupiedPositions(testState))
            {
                if (earlierPositions.Contains(occupied))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static HashSet<Vector2Int> BuildOccupiedPositionSet(List<BlockSnapshot> pathStates)
    {
        HashSet<Vector2Int> positions = new HashSet<Vector2Int>();
        foreach (BlockSnapshot state in pathStates)
        {
            foreach (Vector2Int occupied in GetOccupiedPositions(state))
            {
                positions.Add(occupied);
            }
        }

        return positions;
    }

    private static HashSet<Vector2Int> BuildBaseTiles(LevelData level)
    {
        HashSet<Vector2Int> baseTiles = new HashSet<Vector2Int>(level.TilePositions);
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            baseTiles.Add(special.Position);
            if (special.Type == TileType.Teleport)
            {
                baseTiles.Add(special.TargetPosition);
            }
        }

        return baseTiles;
    }

    private static Dictionary<Vector2Int, SpecialTileData> BuildSpecialByPosition(LevelData level)
    {
        Dictionary<Vector2Int, SpecialTileData> specialByPosition = new Dictionary<Vector2Int, SpecialTileData>();
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            specialByPosition[special.Position] = special;
        }

        return specialByPosition;
    }

    private static string ChooseCenteringPair(BlockSnapshot startState)
    {
        char[] choices;
        if (Mathf.Abs(startState.GridPosition.x) > Mathf.Abs(startState.GridPosition.y))
        {
            choices = startState.GridPosition.x > 0 ? new[] { 'L', 'D', 'U', 'R' } : new[] { 'R', 'U', 'D', 'L' };
        }
        else
        {
            choices = startState.GridPosition.y > 0 ? new[] { 'D', 'L', 'R', 'U' } : new[] { 'U', 'R', 'L', 'D' };
        }

        for (int i = 0; i < choices.Length; i++)
        {
            string candidate = new string(choices[i], 2);
            if (CanApplyPhrase(startState, candidate))
            {
                return candidate;
            }
        }

        return "RR";
    }

    private static string TransformPattern(string pattern, int rotation, bool mirror)
    {
        char[] transformed = new char[pattern.Length];
        for (int i = 0; i < pattern.Length; i++)
        {
            char step = pattern[i];
            if (mirror)
            {
                step = MirrorHorizontal(step);
            }

            transformed[i] = RotateStep(step, rotation);
        }

        return new string(transformed);
    }

    private static char MirrorHorizontal(char step)
    {
        if (step == 'L')
        {
            return 'R';
        }

        if (step == 'R')
        {
            return 'L';
        }

        return step;
    }

    private static char RotateStep(char step, int rotation)
    {
        char result = step;
        for (int i = 0; i < rotation; i++)
        {
            switch (result)
            {
                case 'U':
                    result = 'R';
                    break;
                case 'R':
                    result = 'D';
                    break;
                case 'D':
                    result = 'L';
                    break;
                default:
                    result = 'U';
                    break;
            }
        }

        return result;
    }

    private static void AddPathTiles(LevelData level, List<BlockSnapshot> pathStates)
    {
        foreach (BlockSnapshot state in pathStates)
        {
            foreach (Vector2Int position in GetOccupiedPositions(state))
            {
                AddTile(level, position);
            }
        }

        foreach (SpecialTileData special in level.SpecialTiles)
        {
            AddTile(level, special.Position);
            if (special.Type == TileType.Teleport)
            {
                AddTile(level, special.TargetPosition);
            }
        }

        AddTile(level, level.GoalPosition);
    }

    private static void AddMechanics(LevelData level, List<BlockSnapshot> pathStates, bool usesBridge, bool usesFragile, bool usesHeavyButton, int buttonStateIndex, int firstBridgeStateIndex)
    {
        if (usesBridge)
        {
            int groupId = level.LevelIndex + 1;
            BlockSnapshot buttonState = pathStates[Mathf.Clamp(buttonStateIndex, 0, pathStates.Count - 1)];
            TileType buttonType = usesHeavyButton ? TileType.HeavyButton : TileType.Button;
            level.SpecialTiles.Add(new SpecialTileData(buttonType, buttonState.GridPosition) { GroupId = groupId, HeavyOnly = usesHeavyButton });

            HashSet<Vector2Int> earlierPositions = new HashSet<Vector2Int>();
            for (int i = 0; i < Mathf.Clamp(firstBridgeStateIndex, 0, pathStates.Count); i++)
            {
                foreach (Vector2Int earlier in GetOccupiedPositions(pathStates[i]))
                {
                    earlierPositions.Add(earlier);
                }
            }

            List<SpecialTileData> addedBridges = new List<SpecialTileData>();
            List<Vector2Int> bridgeCandidates = new List<Vector2Int>();
            for (int i = Mathf.Clamp(firstBridgeStateIndex, 0, pathStates.Count - 1); i < pathStates.Count; i++)
            {
                foreach (Vector2Int position in GetOccupiedPositions(pathStates[i]))
                {
                    if (position == buttonState.GridPosition || position == level.GoalPosition || HasSpecial(level, position) || earlierPositions.Contains(position) || bridgeCandidates.Contains(position))
                    {
                        continue;
                    }

                    bridgeCandidates.Add(position);
                }
            }

            foreach (Vector2Int position in bridgeCandidates)
            {
                SpecialTileData bridge = new SpecialTileData(TileType.Bridge, position) { GroupId = groupId };
                level.SpecialTiles.Add(bridge);
                addedBridges.Add(bridge);

                if (!CanReachGoalWithoutActivatingButtons(level, BuildBaseTiles(level), BuildSpecialByPosition(level)))
                {
                    break;
                }
            }

            for (int i = addedBridges.Count - 1; i >= 0; i--)
            {
                SpecialTileData bridge = addedBridges[i];
                level.SpecialTiles.Remove(bridge);
                if (CanReachGoalWithoutActivatingButtons(level, BuildBaseTiles(level), BuildSpecialByPosition(level)))
                {
                    level.SpecialTiles.Add(bridge);
                }
            }
        }

        if (usesFragile)
        {
            for (int i = 1; i < pathStates.Count - 2; i++)
            {
                if (pathStates[i].Orientation == BlockController.BlockOrientation.Standing)
                {
                    continue;
                }

                Vector2Int fragilePosition = GetOccupiedPositions(pathStates[i])[0];
                if (fragilePosition != level.GoalPosition && !HasSpecial(level, fragilePosition) && !IsStandingPositionInPath(pathStates, fragilePosition))
                {
                    level.SpecialTiles.Add(new SpecialTileData(TileType.Fragile, fragilePosition) { BreaksWhenStanding = true });
                    break;
                }
            }
        }
    }

    private static void AddDecorativeTiles(LevelData level, int index)
    {
        List<Vector2Int> basePositions = new List<Vector2Int>(level.TilePositions);
        bool hasBridge = ContainsSpecial(level, TileType.Bridge);
        int maxExtras = hasBridge ? 0 : 4 + index % 5;
        int added = 0;

        foreach (Vector2Int position in basePositions)
        {
            Vector2Int candidate = position + ((Mathf.Abs(position.x + position.y + index) % 2 == 0) ? Vector2Int.right : Vector2Int.up);
            if (!level.TilePositions.Contains(candidate) && !HasSpecial(level, candidate) && !IsNearBridge(level, candidate))
            {
                AddTile(level, candidate);
                added++;
            }

            if (added >= maxExtras)
            {
                return;
            }
        }
    }

    private static void AddMechanicTips(LevelData level)
    {
        if (level.LevelIndex == 0)
        {
            level.MechanicTipKeys.Add("tip_basic_goal");
        }

        if (ContainsSpecial(level, TileType.Button) || ContainsSpecial(level, TileType.HeavyButton))
        {
            level.MechanicTipKeys.Add(ContainsSpecial(level, TileType.HeavyButton) ? "tip_heavy_button" : "tip_button_bridge");
        }

        if (ContainsSpecial(level, TileType.Teleport))
        {
            level.MechanicTipKeys.Add("tip_teleport");
        }

        if (ContainsSpecial(level, TileType.Fragile))
        {
            level.MechanicTipKeys.Add("tip_fragile");
        }
    }

    private static bool ValidateSolutionShape(LevelData level, out string error)
    {
        error = string.Empty;
        int minimumLength = level.LevelIndex < 5 ? 6 : level.LevelIndex < 10 ? 6 : 12;
        if (level.SolutionMoves.Length < minimumLength)
        {
            error = "Solution is too short for this difficulty band. Suggestion: add one simple turn or orientation correction.";
            return false;
        }

        int turns = 0;
        int longestRun = 1;
        int currentRun = 1;
        HashSet<char> uniqueDirections = new HashSet<char>();
        uniqueDirections.Add(level.SolutionMoves[0]);

        for (int i = 1; i < level.SolutionMoves.Length; i++)
        {
            uniqueDirections.Add(level.SolutionMoves[i]);
            if (level.SolutionMoves[i] != level.SolutionMoves[i - 1])
            {
                turns++;
                currentRun = 1;
            }
            else
            {
                currentRun++;
                longestRun = Mathf.Max(longestRun, currentRun);
            }
        }

        int minimumTurns = level.LevelIndex < 5 ? 2 : level.LevelIndex < 10 ? 4 : 4;
        if (turns < minimumTurns)
        {
            error = "Solution is too straight. Turns: " + turns + ". Suggestion: add a safe bend or small correction area.";
            return false;
        }

        int allowedLongestRun = level.LevelIndex < 5 ? 3 : 4;
        if (longestRun > allowedLongestRun)
        {
            error = "Solution has a long straight run of " + longestRun + " moves. Suggestion: break the corridor with a turn.";
            return false;
        }

        int requiredDirections = level.LevelIndex < 2 ? 2 : 3;
        if (uniqueDirections.Count < requiredDirections)
        {
            error = "Solution uses too few directions. Suggestion: require at least one orientation-changing bend.";
            return false;
        }

        return true;
    }

    private static bool ValidateDifficultyProgression(LevelData level, out string error)
    {
        error = string.Empty;
        int moves = level.SolutionMoves.Length;

        if (level.LevelIndex < 5 && moves > 10)
        {
            error = "Level is too long for the first teaching band. Suggestion: keep levels 1-5 short and readable.";
            return false;
        }

        if (level.LevelIndex >= 5 && level.LevelIndex < 10 && moves > 14)
        {
            error = "Level is too long for levels 6-10. Suggestion: add thought, not distance.";
            return false;
        }

        if (level.LevelIndex >= 10 && level.LevelIndex < 15 && moves > 24)
        {
            error = "Bridge intro level is too demanding. Suggestion: shorten the post-button route.";
            return false;
        }

        if (level.LevelIndex >= 15 && level.LevelIndex < 20 && moves > 30)
        {
            error = "Level 16-20 should be medium, not late-game hard. Suggestion: reduce one puzzle phrase.";
            return false;
        }

        return true;
    }

    private static bool ValidateBounds(LevelData level, out string error)
    {
        error = string.Empty;

        LevelVisualFrameManager.VisualFrameBounds bounds;
        if (!LevelVisualFrameManager.TryCalculateBounds(level, out bounds))
        {
            error = "Level bounds could not be calculated for visual framing.";
            return false;
        }

        float safeSize = LevelVisualFrameManager.CalculateSafeSize(bounds.MaxDimension);
        float requiredSafeSize = Mathf.Max(LevelVisualFrameManager.MinimumSafeBackgroundSize, bounds.MaxDimension * LevelVisualFrameManager.SafeBackgroundMultiplier);
        if (safeSize + 0.001f < requiredSafeSize)
        {
            error = "Visual background safe size is too small. Required: " + requiredSafeSize.ToString("0.##") + ".";
            return false;
        }

        if (safeSize < bounds.Width || safeSize < bounds.Depth)
        {
            error = "Visual background does not cover level bounds. Size: " + bounds.Width.ToString("0.##") + "x" + bounds.Depth.ToString("0.##") + ".";
            return false;
        }

        float cameraSize = LevelVisualFrameManager.CalculateOrthographicSize(bounds.MaxDimension);
        if (cameraSize < LevelVisualFrameManager.RecommendedMinOrthographicSize)
        {
            error = "Camera auto-fit is too close for this level.";
            return false;
        }

        return true;
    }

    private static bool ValidateBridgeDesign(LevelData level, HashSet<Vector2Int> baseTiles, Dictionary<Vector2Int, SpecialTileData> specialByPosition, List<BlockSnapshot> pathStates, int firstButtonStep, int firstBridgeStep, bool bridgeOpened, out string error)
    {
        error = string.Empty;
        bool hasBridge = ContainsSpecial(level, TileType.Bridge);
        if (!hasBridge)
        {
            return true;
        }

        if (!bridgeOpened || firstButtonStep < 0)
        {
            error = "Bridge level never activates a button.";
            return false;
        }

        if (firstBridgeStep < 0)
        {
            error = "Bridge level solution never crosses a bridge.";
            return false;
        }

        if (firstBridgeStep <= firstButtonStep)
        {
            error = "Bridge is reached before the button is activated.";
            return false;
        }

        if (!ReturnsToRouteJunction(pathStates, firstButtonStep, firstBridgeStep))
        {
            error = "Button route does not behave like a side route before the bridge.";
            return false;
        }

        if (CanReachGoalWithoutActivatingButtons(level, baseTiles, specialByPosition))
        {
            error = "Goal can be reached without activating the bridge button.";
            return false;
        }

        return true;
    }

    private static bool ValidateTeleportDesign(LevelData level, HashSet<Vector2Int> baseTiles, Dictionary<Vector2Int, SpecialTileData> specialByPosition, bool teleportTriggered, out string error)
    {
        error = string.Empty;
        if (!ContainsSpecial(level, TileType.Teleport))
        {
            return true;
        }

        foreach (SpecialTileData special in level.SpecialTiles)
        {
            if (special.Type != TileType.Teleport)
            {
                continue;
            }

            if (special.TargetPosition == special.Position)
            {
                error = "Teleport at " + special.Position + " targets itself.";
                return false;
            }

            if (!baseTiles.Contains(special.TargetPosition))
            {
                error = "Teleport at " + special.Position + " targets missing tile " + special.TargetPosition + ".";
                return false;
            }
        }

        if (!teleportTriggered)
        {
            error = "Teleport level solution never uses a teleport.";
            return false;
        }

        if (CanReachGoalWithoutUsingTeleports(level, baseTiles, specialByPosition))
        {
            error = "Goal can be reached without using the teleport.";
            return false;
        }

        return true;
    }

    private static bool ReturnsToRouteJunction(List<BlockSnapshot> pathStates, int firstButtonStep, int firstBridgeStep)
    {
        HashSet<string> earlierStandingStates = new HashSet<string>();
        for (int i = 0; i < firstButtonStep && i < pathStates.Count; i++)
        {
            if (pathStates[i].Orientation == BlockController.BlockOrientation.Standing)
            {
                earlierStandingStates.Add(GetStateKey(pathStates[i]));
            }
        }

        for (int i = firstButtonStep + 1; i < firstBridgeStep && i < pathStates.Count; i++)
        {
            if (pathStates[i].Orientation == BlockController.BlockOrientation.Standing && earlierStandingStates.Contains(GetStateKey(pathStates[i])))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CanReachGoalWithoutActivatingButtons(LevelData level, HashSet<Vector2Int> baseTiles, Dictionary<Vector2Int, SpecialTileData> specialByPosition)
    {
        Queue<BlockSnapshot> queue = new Queue<BlockSnapshot>();
        HashSet<string> visited = new HashSet<string>();
        HashSet<int> closedBridgeGroups = new HashSet<int>();

        BlockSnapshot start = new BlockSnapshot(level.StartPosition, level.StartOrientation);
        queue.Enqueue(start);
        visited.Add(GetStateKey(start));

        int explored = 0;
        while (queue.Count > 0 && explored < 20000)
        {
            explored++;
            BlockSnapshot current = queue.Dequeue();
            char[] steps = { 'U', 'D', 'L', 'R' };
            for (int i = 0; i < steps.Length; i++)
            {
                BlockSnapshot next = StepState(current, steps[i]);
                string supportError;
                if (!IsStateSupported(next, baseTiles, specialByPosition, closedBridgeGroups, out supportError))
                {
                    continue;
                }

                // This search answers a design question: "Can the player reach the goal
                // without taking the side route to the button?" Treat touching any button
                // as leaving that no-button route, because a real gameplay run would
                // activate it immediately.
                if (StateTouchesSpecial(next, specialByPosition, TileType.Button) ||
                    StateTouchesSpecial(next, specialByPosition, TileType.HeavyButton))
                {
                    continue;
                }

                if (next.Orientation == BlockController.BlockOrientation.Standing &&
                    specialByPosition.TryGetValue(next.GridPosition, out SpecialTileData special) &&
                    special.Type == TileType.Teleport)
                {
                    next = new BlockSnapshot(special.TargetPosition, next.Orientation);
                    if (!IsStateSupported(next, baseTiles, specialByPosition, closedBridgeGroups, out supportError))
                    {
                        continue;
                    }

                    if (StateTouchesSpecial(next, specialByPosition, TileType.Button) ||
                        StateTouchesSpecial(next, specialByPosition, TileType.HeavyButton))
                    {
                        continue;
                    }
                }

                if (next.Orientation == BlockController.BlockOrientation.Standing && next.GridPosition == level.GoalPosition)
                {
                    return true;
                }

                string key = GetStateKey(next);
                if (!visited.Contains(key))
                {
                    visited.Add(key);
                    queue.Enqueue(next);
                }
            }
        }

        return false;
    }

    private static bool CanReachGoalWithoutUsingTeleports(LevelData level, HashSet<Vector2Int> baseTiles, Dictionary<Vector2Int, SpecialTileData> specialByPosition)
    {
        Queue<SearchNode> queue = new Queue<SearchNode>();
        HashSet<string> visited = new HashSet<string>();
        HashSet<int> openBridgeGroups = new HashSet<int>();

        BlockSnapshot start = new BlockSnapshot(level.StartPosition, level.StartOrientation);
        queue.Enqueue(new SearchNode(start, openBridgeGroups));
        visited.Add(GetSearchStateKey(start, openBridgeGroups));

        int explored = 0;
        while (queue.Count > 0 && explored < 60000)
        {
            explored++;
            SearchNode current = queue.Dequeue();
            char[] steps = { 'U', 'D', 'L', 'R' };
            for (int i = 0; i < steps.Length; i++)
            {
                BlockSnapshot next = StepState(current.Snapshot, steps[i]);
                HashSet<int> nextOpenBridgeGroups = new HashSet<int>(current.OpenBridgeGroups);
                string supportError;
                if (!IsStateSupported(next, baseTiles, specialByPosition, nextOpenBridgeGroups, out supportError))
                {
                    continue;
                }

                if (StateTouchesSpecial(next, specialByPosition, TileType.Teleport))
                {
                    continue;
                }

                ProcessButtons(next, specialByPosition, nextOpenBridgeGroups);

                if (next.Orientation == BlockController.BlockOrientation.Standing && next.GridPosition == level.GoalPosition)
                {
                    return true;
                }

                string key = GetSearchStateKey(next, nextOpenBridgeGroups);
                if (!visited.Contains(key))
                {
                    visited.Add(key);
                    queue.Enqueue(new SearchNode(next, nextOpenBridgeGroups));
                }
            }
        }

        return false;
    }

    private static bool IsStateSupported(BlockSnapshot state, HashSet<Vector2Int> baseTiles, Dictionary<Vector2Int, SpecialTileData> specialByPosition, HashSet<int> openBridgeGroups, out string error)
    {
        error = string.Empty;
        foreach (Vector2Int occupied in GetOccupiedPositions(state))
        {
            if (!baseTiles.Contains(occupied))
            {
                error = "Missing tile at " + occupied + ".";
                return false;
            }

            if (specialByPosition.TryGetValue(occupied, out SpecialTileData special))
            {
                if (special.Type == TileType.Bridge && !openBridgeGroups.Contains(special.GroupId))
                {
                    error = "Bridge at " + occupied + " is closed.";
                    return false;
                }

                if (special.Type == TileType.Fragile && special.BreaksWhenStanding && state.Orientation == BlockController.BlockOrientation.Standing)
                {
                    error = "Standing on fragile tile at " + occupied + ".";
                    return false;
                }
            }
        }

        return true;
    }

    private static bool ProcessButtons(BlockSnapshot state, Dictionary<Vector2Int, SpecialTileData> specialByPosition, HashSet<int> openBridgeGroups, HashSet<int> pressedButtonGroups = null)
    {
        bool openedNewGroup = false;
        foreach (Vector2Int occupied in GetOccupiedPositions(state))
        {
            if (!specialByPosition.TryGetValue(occupied, out SpecialTileData special))
            {
                continue;
            }

            if (special.Type == TileType.Button && !openBridgeGroups.Contains(special.GroupId))
            {
                pressedButtonGroups?.Add(special.GroupId);
                openBridgeGroups.Add(special.GroupId);
                openedNewGroup = true;
            }
            else if (special.Type == TileType.HeavyButton && state.Orientation == BlockController.BlockOrientation.Standing && !openBridgeGroups.Contains(special.GroupId))
            {
                pressedButtonGroups?.Add(special.GroupId);
                openBridgeGroups.Add(special.GroupId);
                openedNewGroup = true;
            }
            else if (special.Type == TileType.Button || (special.Type == TileType.HeavyButton && state.Orientation == BlockController.BlockOrientation.Standing))
            {
                pressedButtonGroups?.Add(special.GroupId);
            }
        }

        return openedNewGroup;
    }

    private static bool StateTouchesSpecial(BlockSnapshot state, Dictionary<Vector2Int, SpecialTileData> specialByPosition, TileType type)
    {
        foreach (Vector2Int occupied in GetOccupiedPositions(state))
        {
            if (specialByPosition.TryGetValue(occupied, out SpecialTileData special) && special.Type == type)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2Int FindTeleportExit(int levelIndex, Vector2Int entry, List<BlockSnapshot> previousPathStates)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = -MaxCoordinate + 2; x <= MaxCoordinate - 2; x++)
        {
            for (int y = -MaxCoordinate + 2; y <= MaxCoordinate - 2; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                if (candidate == entry || !IsTeleportExitIsolated(candidate, previousPathStates))
                {
                    continue;
                }

                candidates.Add(candidate);
            }
        }

        if (candidates.Count == 0)
        {
            return Vector2Int.zero;
        }

        candidates.Sort((a, b) =>
        {
            int distanceCompare = GetMinDistanceFromPath(b, previousPathStates).CompareTo(GetMinDistanceFromPath(a, previousPathStates));
            if (distanceCompare != 0)
            {
                return distanceCompare;
            }

            int aTieBreaker = Mathf.Abs(a.x * 31 + a.y * 17 + levelIndex * 13);
            int bTieBreaker = Mathf.Abs(b.x * 31 + b.y * 17 + levelIndex * 13);
            return aTieBreaker.CompareTo(bTieBreaker);
        });

        return candidates[0];
    }

    private static bool IsTeleportExitIsolated(Vector2Int candidate, List<BlockSnapshot> previousPathStates)
    {
        return GetMinDistanceFromPath(candidate, previousPathStates) >= 8;
    }

    private static int GetMinDistanceFromPath(Vector2Int candidate, List<BlockSnapshot> pathStates)
    {
        int minDistance = int.MaxValue;
        foreach (BlockSnapshot state in pathStates)
        {
            foreach (Vector2Int occupied in GetOccupiedPositions(state))
            {
                int distance = Mathf.Abs(candidate.x - occupied.x) + Mathf.Abs(candidate.y - occupied.y);
                minDistance = Mathf.Min(minDistance, distance);
            }
        }

        return minDistance;
    }

    private static string GetLevelName(int index)
    {
        string[] groups = { "Orientation Basics", "Bridge Lab", "Portal Drift", "Fragile Logic", "Neon Circuit", "Final Grid" };
        int group = Mathf.Clamp(index / 10, 0, groups.Length - 1);
        return groups[group] + " " + ((index % 10) + 1);
    }

    private static Vector2Int StepToDirection(char step)
    {
        switch (step)
        {
            case 'L':
                return Vector2Int.left;
            case 'U':
                return Vector2Int.up;
            case 'D':
                return Vector2Int.down;
            default:
                return Vector2Int.right;
        }
    }

    private static void AddTile(LevelData level, Vector2Int position)
    {
        if (!level.TilePositions.Contains(position))
        {
            level.TilePositions.Add(position);
        }
    }

    private static bool HasSpecial(LevelData level, Vector2Int position)
    {
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            if (special.Position == position)
            {
                return true;
            }
        }

        return false;
    }

    private static bool ContainsSpecial(LevelData level, TileType type)
    {
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            if (special.Type == type)
            {
                return true;
            }
        }

        return false;
    }

    private static int CountSpecial(LevelData level, TileType type)
    {
        int count = 0;
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            if (special.Type == type)
            {
                count++;
            }
        }

        return count;
    }

    private static bool IsNearBridge(LevelData level, Vector2Int position)
    {
        foreach (SpecialTileData special in level.SpecialTiles)
        {
            if (special.Type == TileType.Bridge)
            {
                int distance = Mathf.Abs(position.x - special.Position.x) + Mathf.Abs(position.y - special.Position.y);
                if (distance <= 1)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool IsStandingPositionInPath(List<BlockSnapshot> pathStates, Vector2Int position)
    {
        foreach (BlockSnapshot state in pathStates)
        {
            if (state.Orientation == BlockController.BlockOrientation.Standing && state.GridPosition == position)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetStateKey(BlockSnapshot state)
    {
        return state.GridPosition.x + "," + state.GridPosition.y + "," + state.Orientation;
    }

    private static string GetSearchStateKey(BlockSnapshot state, HashSet<int> openBridgeGroups)
    {
        List<int> bridges = new List<int>(openBridgeGroups);
        bridges.Sort();
        return GetStateKey(state) + "|B:" + string.Join(",", bridges);
    }

    private static string GetReplayStateKey(BlockSnapshot state, HashSet<int> openBridgeGroups, HashSet<int> pressedButtonGroups, HashSet<string> brokenFragilePositions)
    {
        List<int> bridges = new List<int>(openBridgeGroups);
        List<int> buttons = new List<int>(pressedButtonGroups);
        List<string> fragiles = new List<string>(brokenFragilePositions);

        bridges.Sort();
        buttons.Sort();
        fragiles.Sort();

        return GetStateKey(state) + "|B:" + string.Join(",", bridges) + "|P:" + string.Join(",", buttons) + "|F:" + string.Join(",", fragiles);
    }

    private struct SearchNode
    {
        public BlockSnapshot Snapshot;
        public HashSet<int> OpenBridgeGroups;

        public SearchNode(BlockSnapshot snapshot, HashSet<int> openBridgeGroups)
        {
            Snapshot = snapshot;
            OpenBridgeGroups = new HashSet<int>(openBridgeGroups);
        }
    }
}
