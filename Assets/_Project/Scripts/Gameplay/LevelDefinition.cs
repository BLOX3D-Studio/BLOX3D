using UnityEngine;

public class LevelDefinition : MonoBehaviour
{
    [SerializeField] private int levelNumber = 1;
    [SerializeField] private string levelName = "Level 1";
    [SerializeField] private Vector2Int startGridPosition;
    [SerializeField] private BlockController.BlockOrientation startOrientation = BlockController.BlockOrientation.Standing;
    [SerializeField] private Vector2Int goalGridPosition;
    [SerializeField] private string solutionMoves;
    [SerializeField] private string[] solutionSteps;
    [SerializeField] private int parMoves;
    [SerializeField] private int difficulty = 1;
    [SerializeField] private int themeIndex;
    [SerializeField] private string[] mechanicTipKeys;

    public int LevelNumber => levelNumber;
    public string LevelName => levelName;
    public Vector2Int StartGridPosition => startGridPosition;
    public BlockController.BlockOrientation StartOrientation => startOrientation;
    public Vector2Int GoalGridPosition => goalGridPosition;
    public string SolutionMoves => solutionMoves;
    public string[] SolutionSteps => solutionSteps;
    public int ParMoves => parMoves;
    public int Difficulty => difficulty;
    public int ThemeIndex => themeIndex;
    public string[] MechanicTipKeys => mechanicTipKeys;

    public void Configure(int newLevelNumber, string newLevelName, Vector2Int newStartGridPosition, Vector2Int newGoalGridPosition, string[] newSolutionSteps)
    {
        levelNumber = newLevelNumber;
        levelName = newLevelName;
        startGridPosition = newStartGridPosition;
        goalGridPosition = newGoalGridPosition;
        solutionSteps = newSolutionSteps;
        solutionMoves = string.Empty;
        parMoves = newSolutionSteps != null ? newSolutionSteps.Length : 0;
        gameObject.name = "Level " + levelNumber + " - " + levelName;
    }

    public void Configure(LevelData data)
    {
        levelNumber = data.LevelIndex + 1;
        levelName = data.LevelName;
        startGridPosition = data.StartPosition;
        startOrientation = data.StartOrientation;
        goalGridPosition = data.GoalPosition;
        solutionMoves = data.SolutionMoves;
        parMoves = data.ParMoves;
        difficulty = data.Difficulty;
        themeIndex = data.ThemeIndex;
        mechanicTipKeys = data.MechanicTipKeys.ToArray();
        solutionSteps = ConvertMovesToLabels(solutionMoves);
        gameObject.name = "Level " + levelNumber + " - " + levelName;
    }

    private string[] ConvertMovesToLabels(string moves)
    {
        string[] labels = new string[moves.Length];
        for (int i = 0; i < moves.Length; i++)
        {
            switch (moves[i])
            {
                case 'U':
                    labels[i] = "W / Up Arrow";
                    break;
                case 'D':
                    labels[i] = "S / Down Arrow";
                    break;
                case 'L':
                    labels[i] = "A / Left Arrow";
                    break;
                default:
                    labels[i] = "D / Right Arrow";
                    break;
            }
        }

        return labels;
    }
}
