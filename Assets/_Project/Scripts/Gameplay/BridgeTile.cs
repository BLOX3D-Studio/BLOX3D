using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Tile))]
public class BridgeTile : MonoBehaviour
{
    [SerializeField] private int groupId;
    [SerializeField] private bool open;
    [SerializeField] private Vector3 closedOffset = new Vector3(0f, -0.42f, 0f);

    private Tile tile;
    [SerializeField] private Vector3 openLocalPosition;
    [SerializeField] private bool openPositionRecorded;
    private Coroutine animationRoutine;

    public int GroupId => groupId;
    public bool IsOpen => open;

    private void Awake()
    {
        tile = GetComponent<Tile>();
        if (!openPositionRecorded)
        {
            openLocalPosition = transform.localPosition;
            openPositionRecorded = true;
        }
    }

    public void Configure(int newGroupId, bool startsOpen)
    {
        groupId = newGroupId;
        open = startsOpen;
        if (!openPositionRecorded)
        {
            openLocalPosition = transform.localPosition;
            openPositionRecorded = true;
        }
        if (tile == null)
        {
            tile = GetComponent<Tile>();
        }

        ApplyImmediate();
    }

    public void ResetBridge()
    {
        open = false;
        ApplyImmediate();
    }

    public void SetOpen(bool value)
    {
        if (open == value)
        {
            return;
        }

        open = value;
        if (tile != null)
        {
            tile.SetActiveState(open);
        }

        if (animationRoutine != null)
        {
            StopCoroutine(animationRoutine);
        }

        animationRoutine = StartCoroutine(AnimateBridge(open ? openLocalPosition : openLocalPosition + closedOffset));
        if (open)
        {
            AudioManager.EnsureExists().PlayBridgeOpenSound();
        }
    }

    private void ApplyImmediate()
    {
        if (tile != null)
        {
            tile.SetActiveState(open);
        }

        transform.localPosition = open ? openLocalPosition : openLocalPosition + closedOffset;
    }

    private IEnumerator AnimateBridge(Vector3 targetPosition)
    {
        Vector3 start = transform.localPosition;
        float elapsed = 0f;

        while (elapsed < 0.28f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.28f);
            float eased = t * t * (3f - 2f * t);
            transform.localPosition = Vector3.Lerp(start, targetPosition, eased);
            yield return null;
        }

        transform.localPosition = targetPosition;
    }
}
