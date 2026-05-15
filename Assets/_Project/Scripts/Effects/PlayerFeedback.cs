using System.Collections;
using UnityEngine;

public class PlayerFeedback : MonoBehaviour
{
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color winGlow = new Color(1f, 0.84f, 0.28f);
    [SerializeField] private Color fallGlow = new Color(1f, 0.18f, 0.12f);

    private Material runtimeMaterial;
    private Vector3 baseScale;
    private Coroutine feedbackRoutine;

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

    public void PlayWinFeedback()
    {
        PlayFeedback(winGlow, 1.08f, 0.32f);
    }

    public void PlayFallFeedback()
    {
        PlayFeedback(fallGlow, 0.94f, 0.22f);
    }

    private void PlayFeedback(Color color, float scaleMultiplier, float duration)
    {
        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
        }

        feedbackRoutine = StartCoroutine(FeedbackRoutine(color, scaleMultiplier, duration));
    }

    private IEnumerator FeedbackRoutine(Color color, float scaleMultiplier, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float pulse = Mathf.Sin(t * Mathf.PI);
            transform.localScale = Vector3.Lerp(baseScale, baseScale * scaleMultiplier, pulse);

            if (runtimeMaterial != null && runtimeMaterial.HasProperty("_EmissionColor"))
            {
                runtimeMaterial.SetColor("_EmissionColor", color * Mathf.Lerp(0.4f, 1.8f, pulse));
            }

            yield return null;
        }

        transform.localScale = baseScale;
    }
}
