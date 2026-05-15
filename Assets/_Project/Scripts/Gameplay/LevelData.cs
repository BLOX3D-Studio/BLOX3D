using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LevelData
{
    public int LevelIndex;
    public string LevelName;
    public Vector2Int StartPosition;
    public BlockController.BlockOrientation StartOrientation;
    public Vector2Int GoalPosition;
    public string SolutionMoves;
    public int ParMoves;
    public int Difficulty;
    public int ThemeIndex;
    public readonly List<Vector2Int> TilePositions = new List<Vector2Int>();
    public readonly List<SpecialTileData> SpecialTiles = new List<SpecialTileData>();
    public readonly List<string> MechanicTipKeys = new List<string>();
}

[Serializable]
public class SpecialTileData
{
    public TileType Type;
    public Vector2Int Position;
    public int GroupId;
    public Vector2Int TargetPosition;
    public bool HeavyOnly;
    public bool BreaksWhenStanding;

    public SpecialTileData(TileType type, Vector2Int position)
    {
        Type = type;
        Position = position;
    }
}

public struct BlockSnapshot
{
    public Vector2Int GridPosition;
    public BlockController.BlockOrientation Orientation;

    public BlockSnapshot(Vector2Int gridPosition, BlockController.BlockOrientation orientation)
    {
        GridPosition = gridPosition;
        Orientation = orientation;
    }

    public bool Matches(BlockController block)
    {
        return block != null && block.CurrentGridPosition == GridPosition && block.CurrentOrientation == Orientation;
    }
}
