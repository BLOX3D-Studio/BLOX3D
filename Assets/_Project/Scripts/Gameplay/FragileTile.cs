using UnityEngine;

[RequireComponent(typeof(Tile))]
public class FragileTile : MonoBehaviour
{
    [SerializeField] private bool breaksWhenStanding = true;
    [SerializeField] private bool broken;

    private Tile tile;
    private Renderer fragileRenderer;
    private Color startColor;

    public bool BreaksWhenStanding => breaksWhenStanding;
    public bool IsBroken => broken;

    private void Awake()
    {
        tile = GetComponent<Tile>();
        fragileRenderer = GetComponent<Renderer>();
        if (fragileRenderer != null && fragileRenderer.sharedMaterial != null)
        {
            startColor = fragileRenderer.sharedMaterial.color;
        }
    }

    public void Configure(bool newBreaksWhenStanding)
    {
        breaksWhenStanding = newBreaksWhenStanding;
    }

    public void ResetFragile()
    {
        broken = false;
        if (tile != null)
        {
            tile.SetActiveState(true);
        }

        if (fragileRenderer != null && fragileRenderer.material != null)
        {
            fragileRenderer.material.color = startColor;
        }
    }

    public bool ShouldBreak(BlockController block)
    {
        return block != null && !broken && breaksWhenStanding && block.IsStanding();
    }

    public void BreakTile()
    {
        broken = true;
        if (tile != null)
        {
            tile.SetActiveState(false);
        }

        if (fragileRenderer != null && fragileRenderer.material != null)
        {
            fragileRenderer.material.color = new Color(0.18f, 0.08f, 0.09f, 0.55f);
        }

        AudioManager.EnsureExists().PlayFragileSound();
    }
}
