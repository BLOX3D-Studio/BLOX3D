using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(5.5f, 6.5f, -7f);
    [SerializeField] private float smoothTime = 0.16f;
    [SerializeField] private float rotationSpeed = 9f;
    [SerializeField] private float lookHeight = 0.2f;
    [SerializeField] private bool useLevelAutoFit = true;
    [SerializeField] private float minOrthographicSize = LevelVisualFrameManager.RecommendedMinOrthographicSize;
    [SerializeField] private float maxOrthographicSize = LevelVisualFrameManager.RecommendedMaxOrthographicSize;
    [SerializeField] private float minPerspectiveDistance = LevelVisualFrameManager.RecommendedMinPerspectiveDistance;
    [SerializeField] private float maxPerspectiveDistance = LevelVisualFrameManager.RecommendedMaxPerspectiveDistance;

    private Camera followCamera;
    private Vector3 velocity;
    private Vector3 levelCenter;
    private float targetOrthographicSize = LevelVisualFrameManager.RecommendedMinOrthographicSize;
    private float targetPerspectiveDistance = LevelVisualFrameManager.RecommendedMinPerspectiveDistance;
    private float orthographicVelocity;
    private float levelCenterWeight = 0.3f;
    private bool snapOnNextLateUpdate = true;

    private void Awake()
    {
        minOrthographicSize = Mathf.Max(minOrthographicSize, LevelVisualFrameManager.RecommendedMinOrthographicSize);
        maxOrthographicSize = Mathf.Max(maxOrthographicSize, LevelVisualFrameManager.RecommendedMaxOrthographicSize);
        minPerspectiveDistance = Mathf.Max(minPerspectiveDistance, LevelVisualFrameManager.RecommendedMinPerspectiveDistance);
        maxPerspectiveDistance = Mathf.Max(maxPerspectiveDistance, LevelVisualFrameManager.RecommendedMaxPerspectiveDistance);

        followCamera = GetComponent<Camera>();
        if (followCamera != null)
        {
            targetOrthographicSize = Mathf.Clamp(followCamera.orthographicSize, minOrthographicSize, maxOrthographicSize);
            targetPerspectiveDistance = Mathf.Clamp(offset.magnitude, minPerspectiveDistance, maxPerspectiveDistance);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 focus = target.position;
        if (useLevelAutoFit)
        {
            focus = Vector3.Lerp(target.position, levelCenter, levelCenterWeight);
        }

        Vector3 desiredPosition = CalculateDesiredPosition(focus);
        if (snapOnNextLateUpdate)
        {
            transform.position = desiredPosition;
            velocity = Vector3.zero;
            snapOnNextLateUpdate = false;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
        }

        if (followCamera != null && followCamera.orthographic)
        {
            followCamera.orthographicSize = Mathf.SmoothDamp(followCamera.orthographicSize, targetOrthographicSize, ref orthographicVelocity, smoothTime);
        }

        Vector3 lookPosition = focus + Vector3.up * lookHeight;
        Vector3 lookDirection = lookPosition - transform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(lookDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, Time.deltaTime * rotationSpeed);
        }
    }

    public void Configure(Transform newTarget, Vector3 newOffset)
    {
        target = newTarget;
        offset = newOffset;
        targetPerspectiveDistance = Mathf.Clamp(offset.magnitude, minPerspectiveDistance, maxPerspectiveDistance);
        snapOnNextLateUpdate = true;
    }

    public void ConfigureCameraLimits(float newMinOrthographicSize, float newMaxOrthographicSize, float newMinPerspectiveDistance, float newMaxPerspectiveDistance)
    {
        minOrthographicSize = Mathf.Max(newMinOrthographicSize, LevelVisualFrameManager.RecommendedMinOrthographicSize);
        maxOrthographicSize = Mathf.Max(newMaxOrthographicSize, minOrthographicSize);
        minPerspectiveDistance = Mathf.Max(newMinPerspectiveDistance, LevelVisualFrameManager.RecommendedMinPerspectiveDistance);
        maxPerspectiveDistance = Mathf.Max(newMaxPerspectiveDistance, minPerspectiveDistance);
    }

    public void ConfigureLevelBounds(LevelDefinition level)
    {
        LevelVisualFrameManager.VisualFrameBounds bounds;
        if (!LevelVisualFrameManager.TryCalculateBounds(level, out bounds))
        {
            useLevelAutoFit = false;
            targetOrthographicSize = minOrthographicSize;
            targetPerspectiveDistance = minPerspectiveDistance;
            snapOnNextLateUpdate = true;
            return;
        }

        ConfigureLevelFrame(bounds);
    }

    public void ConfigureLevelFrame(LevelVisualFrameManager.VisualFrameBounds bounds)
    {
        levelCenter = bounds.Center;
        targetOrthographicSize = LevelVisualFrameManager.CalculateOrthographicSize(bounds.MaxDimension, minOrthographicSize, maxOrthographicSize);
        targetPerspectiveDistance = LevelVisualFrameManager.CalculatePerspectiveDistance(bounds.MaxDimension, minPerspectiveDistance, maxPerspectiveDistance);
        levelCenterWeight = Mathf.Lerp(0.3f, 0.55f, Mathf.InverseLerp(10f, 28f, bounds.MaxDimension));
        useLevelAutoFit = true;
        snapOnNextLateUpdate = true;
    }

    private Vector3 CalculateDesiredPosition(Vector3 focus)
    {
        if (followCamera != null && followCamera.orthographic)
        {
            float zoomFactor = Mathf.Clamp(targetOrthographicSize / minOrthographicSize, 1f, 3.3f);
            return focus + offset * zoomFactor;
        }

        Vector3 direction = offset.sqrMagnitude > 0.001f ? offset.normalized : new Vector3(0.5f, 0.62f, -0.6f).normalized;
        return focus + direction * targetPerspectiveDistance;
    }
}
