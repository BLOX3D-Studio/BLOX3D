using UnityEngine;

[RequireComponent(typeof(Tile))]
public class ButtonTile : MonoBehaviour
{
    [SerializeField] private int groupId;
    [SerializeField] private bool heavyOnly;
    [SerializeField] private bool pressed;

    private Vector3 startLocalPosition;
    private Renderer buttonRenderer;
    private Color startColor;

    public int GroupId => groupId;
    public bool HeavyOnly => heavyOnly;
    public bool IsPressed => pressed;

    private void Awake()
    {
        startLocalPosition = transform.localPosition;
        buttonRenderer = GetComponent<Renderer>();
        if (buttonRenderer != null)
        {
            startColor = buttonRenderer.sharedMaterial != null ? buttonRenderer.sharedMaterial.color : Color.white;
        }
    }

    public void Configure(int newGroupId, bool newHeavyOnly)
    {
        groupId = newGroupId;
        heavyOnly = newHeavyOnly;
    }

    public void ResetButton()
    {
        pressed = false;
        transform.localPosition = startLocalPosition;
        SetButtonColor(startColor);
    }

    public bool CanActivate(BlockController block)
    {
        return block != null && (!heavyOnly || block.IsStanding());
    }

    public bool CanActivateForOrientation(BlockController.BlockOrientation orientation)
    {
        return !heavyOnly || orientation == BlockController.BlockOrientation.Standing;
    }

    public void Activate()
    {
        if (pressed)
        {
            return;
        }

        pressed = true;
        transform.localPosition = startLocalPosition + Vector3.down * 0.08f;
        SetButtonColor(heavyOnly ? new Color(1f, 0.64f, 0.24f) : new Color(0.42f, 1f, 0.72f));
        AudioManager.EnsureExists().PlayButtonActivateSound();
    }

    private void SetButtonColor(Color color)
    {
        if (buttonRenderer != null && buttonRenderer.material != null)
        {
            buttonRenderer.material.color = color;
        }
    }
}
