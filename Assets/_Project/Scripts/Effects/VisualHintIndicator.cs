using System.Collections;
using UnityEngine;

public class VisualHintIndicator : MonoBehaviour
{
    [SerializeField] private float visibleTime = 1.15f;
    [SerializeField] private float distanceFromBlock = 1.35f;

    private Coroutine showRoutine;

    private void Awake()
    {
    }

    public void Show(Vector3 blockPosition, Vector2Int direction)
    {
        if (direction == Vector2Int.zero)
        {
            Hide();
            return;
        }

        gameObject.SetActive(true);
        Vector3 worldDirection = new Vector3(direction.x, 0f, direction.y).normalized;
        transform.position = blockPosition + worldDirection * distanceFromBlock + Vector3.up * 0.28f;
        transform.rotation = Quaternion.LookRotation(worldDirection, Vector3.up);

        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
        }

        showRoutine = StartCoroutine(HideAfterDelay());
    }

    public void Hide()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        gameObject.SetActive(false);
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSecondsRealtime(visibleTime);
        gameObject.SetActive(false);
        showRoutine = null;
    }
}
