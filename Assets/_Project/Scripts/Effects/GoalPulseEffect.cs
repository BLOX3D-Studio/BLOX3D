using UnityEngine;

public class GoalPulseEffect : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color emissionColor = new Color(0.35f, 1f, 0.65f);
    [SerializeField] private float pulseSpeed = 2.4f;
    [SerializeField] private float scaleAmount = 0.08f;

    private Material runtimeMaterial;
    private Vector3 baseScale;

    private void Awake()
    {
        if (targetRenderer == null)
        {
            targetRenderer = GetComponent<Renderer>();
        }

        baseScale = transform.localScale;

        if (targetRenderer != null)
        {
            runtimeMaterial = targetRenderer.material;
            runtimeMaterial.EnableKeyword("_EMISSION");
        }
    }

    private void Update()
    {
        float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        transform.localScale = baseScale * (1f + pulse * scaleAmount);

        if (runtimeMaterial != null && runtimeMaterial.HasProperty("_EmissionColor"))
        {
            runtimeMaterial.SetColor("_EmissionColor", emissionColor * Mathf.Lerp(0.7f, 1.8f, pulse));
        }
    }
}
