using UnityEngine;

public class SimpleWinEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem winParticles;

    private void Awake()
    {
        if (winParticles == null)
        {
            winParticles = GetComponent<ParticleSystem>();
        }
    }

    public void Play(Vector3 position)
    {
        transform.position = position;

        if (winParticles != null)
        {
            winParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            winParticles.Play();
        }
    }
}
