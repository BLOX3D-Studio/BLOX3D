using UnityEngine;

[RequireComponent(typeof(Tile))]
public class TeleportTile : MonoBehaviour
{
    [SerializeField] private Vector2Int targetGridPosition;
    [SerializeField] private int pairId;

    public Vector2Int TargetGridPosition => targetGridPosition;
    public int PairId => pairId;

    public void Configure(Vector2Int newTargetGridPosition, int newPairId)
    {
        targetGridPosition = newTargetGridPosition;
        pairId = newPairId;
    }
}
