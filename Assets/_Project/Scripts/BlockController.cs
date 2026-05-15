using System.Collections;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class BlockController : MonoBehaviour
{
    public enum BlockOrientation
    {
        Standing,
        LyingX,
        LyingZ
    }

    [Header("Grid State")]
    [SerializeField] private Vector2Int startGridPosition;
    [SerializeField] private BlockOrientation startOrientation = BlockOrientation.Standing;
    [SerializeField] private float tileTopY = 0.1f;

    [Header("Movement")]
    [SerializeField] private float moveDuration = 0.22f;

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    private Vector2Int currentGridPosition;
    private BlockOrientation currentOrientation;
    private bool isMoving;

    public bool IsMoving => isMoving;
    public Vector2Int CurrentGridPosition => currentGridPosition;
    public BlockOrientation CurrentOrientation => currentOrientation;

    private void Awake()
    {
        currentGridPosition = startGridPosition;
        currentOrientation = startOrientation;
        SnapToLogicalState();
    }

    private void Start()
    {
        if (gameManager == null)
        {
            gameManager = FindObjectOfType<GameManager>();
        }
    }

    private void Update()
    {
        if (isMoving || (gameManager != null && !gameManager.CanPlayerMove))
        {
            return;
        }

        Vector2Int direction = ReadMoveInput();
        if (direction != Vector2Int.zero)
        {
            StartCoroutine(Roll(direction));
        }
    }

    public void Configure(GameManager newGameManager, Vector2Int newStartGridPosition, BlockOrientation newStartOrientation, float newTileTopY)
    {
        gameManager = newGameManager;
        startGridPosition = newStartGridPosition;
        startOrientation = newStartOrientation;
        tileTopY = newTileTopY;
        currentGridPosition = startGridPosition;
        currentOrientation = startOrientation;
        SnapToLogicalState();
    }

    public void ResetBlock(Vector3 worldPosition, Quaternion worldRotation, Vector2Int gridPosition, BlockOrientation orientation)
    {
        StopAllCoroutines();
        isMoving = false;

        currentGridPosition = gridPosition;
        currentOrientation = orientation;
        transform.SetPositionAndRotation(worldPosition, worldRotation);
        SnapToLogicalState();
    }

    public void SetLogicalState(Vector2Int gridPosition, BlockOrientation orientation)
    {
        StopAllCoroutines();
        isMoving = false;
        currentGridPosition = gridPosition;
        currentOrientation = orientation;
        SnapToLogicalState();
    }

    public bool IsStanding()
    {
        return currentOrientation == BlockOrientation.Standing;
    }

    public bool IsLying()
    {
        return currentOrientation != BlockOrientation.Standing;
    }

    public bool IsLyingOnX()
    {
        return currentOrientation == BlockOrientation.LyingX;
    }

    public bool IsLyingOnZ()
    {
        return currentOrientation == BlockOrientation.LyingZ;
    }

    public Vector2Int[] GetOccupiedGridPositions()
    {
        if (currentOrientation == BlockOrientation.Standing)
        {
            return new[] { currentGridPosition };
        }

        if (currentOrientation == BlockOrientation.LyingX)
        {
            return new[]
            {
                currentGridPosition,
                currentGridPosition + Vector2Int.right
            };
        }

        return new[]
        {
            currentGridPosition,
            currentGridPosition + Vector2Int.up
        };
    }

    private Vector2Int ReadMoveInput()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
            {
                return Vector2Int.up;
            }

            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                return Vector2Int.down;
            }

            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
            {
                return Vector2Int.right;
            }

            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
            {
                return Vector2Int.left;
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            return Vector2Int.up;
        }

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            return Vector2Int.down;
        }

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            return Vector2Int.right;
        }

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            return Vector2Int.left;
        }
#endif

        return Vector2Int.zero;
    }

    private IEnumerator Roll(Vector2Int direction)
    {
        // One roll is treated as one complete grid move. Input stays locked until this coroutine ends.
        isMoving = true;

        if (gameManager != null)
        {
            gameManager.CaptureUndoState(this);
        }

        AudioManager.EnsureExists().PlayMoveSound();

        Vector3 pivot = GetRollPivot(direction);
        Vector3 axis = GetRollAxis(direction);
        float targetAngle = GetSignedRollAngle(direction);

        CalculateNextState(direction, out Vector2Int nextGridPosition, out BlockOrientation nextOrientation);

        float elapsed = 0f;
        float previousAngle = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / moveDuration);
            float easedT = t * t * (3f - 2f * t);
            float currentAngle = Mathf.Lerp(0f, targetAngle, easedT);
            float deltaAngle = currentAngle - previousAngle;

            transform.RotateAround(pivot, axis, deltaAngle);
            previousAngle = currentAngle;

            yield return null;
        }

        currentGridPosition = nextGridPosition;
        currentOrientation = nextOrientation;
        SnapToLogicalState();

        isMoving = false;

        if (gameManager != null)
        {
            gameManager.RegisterMove(direction);
            gameManager.CheckBlockState(this);
        }
    }

    private Vector3 GetRollPivot(Vector2Int direction)
    {
        Vector3 halfExtents = GetCurrentHalfExtents();

        return transform.position + new Vector3(
            direction.x * halfExtents.x,
            -halfExtents.y,
            direction.y * halfExtents.z
        );
    }

    private Vector3 GetCurrentHalfExtents()
    {
        switch (currentOrientation)
        {
            case BlockOrientation.LyingX:
                return new Vector3(1f, 0.5f, 0.5f);
            case BlockOrientation.LyingZ:
                return new Vector3(0.5f, 0.5f, 1f);
            default:
                return new Vector3(0.5f, 1f, 0.5f);
        }
    }

    private Vector3 GetRollAxis(Vector2Int direction)
    {
        if (direction.y != 0)
        {
            return Vector3.right;
        }

        return Vector3.forward;
    }

    private float GetSignedRollAngle(Vector2Int direction)
    {
        if (direction.y != 0)
        {
            return direction.y * 90f;
        }

        return -direction.x * 90f;
    }

    private void CalculateNextState(Vector2Int direction, out Vector2Int nextGridPosition, out BlockOrientation nextOrientation)
    {
        // currentGridPosition always stores the lowest/left-most occupied tile for lying states.
        nextGridPosition = currentGridPosition;
        nextOrientation = currentOrientation;

        if (currentOrientation == BlockOrientation.Standing)
        {
            if (direction.x > 0)
            {
                nextGridPosition += Vector2Int.right;
                nextOrientation = BlockOrientation.LyingX;
            }
            else if (direction.x < 0)
            {
                nextGridPosition += Vector2Int.left * 2;
                nextOrientation = BlockOrientation.LyingX;
            }
            else if (direction.y > 0)
            {
                nextGridPosition += Vector2Int.up;
                nextOrientation = BlockOrientation.LyingZ;
            }
            else if (direction.y < 0)
            {
                nextGridPosition += Vector2Int.down * 2;
                nextOrientation = BlockOrientation.LyingZ;
            }

            return;
        }

        if (currentOrientation == BlockOrientation.LyingX)
        {
            if (direction.x > 0)
            {
                nextGridPosition += Vector2Int.right * 2;
                nextOrientation = BlockOrientation.Standing;
            }
            else if (direction.x < 0)
            {
                nextGridPosition += Vector2Int.left;
                nextOrientation = BlockOrientation.Standing;
            }
            else
            {
                nextGridPosition += direction;
            }

            return;
        }

        if (direction.y > 0)
        {
            nextGridPosition += Vector2Int.up * 2;
            nextOrientation = BlockOrientation.Standing;
        }
        else if (direction.y < 0)
        {
            nextGridPosition += Vector2Int.down;
            nextOrientation = BlockOrientation.Standing;
        }
        else
        {
            nextGridPosition += direction;
        }
    }

    private void SnapToLogicalState()
    {
        transform.SetPositionAndRotation(GetWorldPositionForState(), GetWorldRotationForState());
    }

    private Vector3 GetWorldPositionForState()
    {
        if (currentOrientation == BlockOrientation.Standing)
        {
            return new Vector3(currentGridPosition.x, tileTopY + 1f, currentGridPosition.y);
        }

        if (currentOrientation == BlockOrientation.LyingX)
        {
            return new Vector3(currentGridPosition.x + 0.5f, tileTopY + 0.5f, currentGridPosition.y);
        }

        return new Vector3(currentGridPosition.x, tileTopY + 0.5f, currentGridPosition.y + 0.5f);
    }

    private Quaternion GetWorldRotationForState()
    {
        if (currentOrientation == BlockOrientation.LyingX)
        {
            return Quaternion.Euler(0f, 0f, -90f);
        }

        if (currentOrientation == BlockOrientation.LyingZ)
        {
            return Quaternion.Euler(90f, 0f, 0f);
        }

        return Quaternion.identity;
    }
}
