using UnityEngine;

public enum TileType
{
    Normal,
    Goal,
    Button,
    HeavyButton,
    Teleport,
    Fragile,
    Bridge
}

public class Tile : MonoBehaviour
{
    [SerializeField] private TileType tileType = TileType.Normal;
    [SerializeField] private Vector2Int gridPosition;
    [SerializeField] private bool isActive = true;
    [SerializeField] private int groupId;
    [SerializeField] private Vector2Int targetGridPosition;

    public TileType Type => tileType;
    public Vector2Int GridPosition => gridPosition;
    public bool IsActive => isActive;
    public int GroupId => groupId;
    public Vector2Int TargetGridPosition => targetGridPosition;

    public void Setup(TileType newType, Vector2Int newGridPosition)
    {
        Setup(newType, newGridPosition, 0, Vector2Int.zero, true);
    }

    public void Setup(TileType newType, Vector2Int newGridPosition, int newGroupId, Vector2Int newTargetGridPosition, bool newIsActive)
    {
        tileType = newType;
        gridPosition = newGridPosition;
        groupId = newGroupId;
        targetGridPosition = newTargetGridPosition;
        isActive = newIsActive;
        gameObject.name = newType + " Tile " + newGridPosition;
    }

    public void SetActiveState(bool active)
    {
        isActive = active;
    }

    private void Reset()
    {
        RefreshGridPositionFromTransform();
    }

    private void OnValidate()
    {
        RefreshGridPositionFromTransform();
    }

    private void Awake()
    {
        RefreshGridPositionFromTransform();
    }

    private void RefreshGridPositionFromTransform()
    {
        gridPosition = new Vector2Int(
            Mathf.RoundToInt(transform.position.x),
            Mathf.RoundToInt(transform.position.z)
        );
    }
}
