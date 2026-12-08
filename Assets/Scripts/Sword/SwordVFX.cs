using UnityEngine;

public class SwordVFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer swordRenderer;

    [Header("Trails & Particles")]
    [SerializeField] private TrailRenderer[] trails;
    [SerializeField] private ParticleSystem[] swingParticles;

    private bool wasVisible;
    private bool pendingStart;

    private void Awake()
    {
        SetEmitting(false);
    }

    public void OnSwingTriggered()
    {
        pendingStart = true;
    }

    private void LateUpdate()
    {
        bool isVisible = swordRenderer != null && swordRenderer.enabled;

        if (isVisible && (pendingStart || !wasVisible))
        {
            pendingStart = false;
            StartEffects();
        }
        else if (!isVisible && wasVisible)
        {
            SetEmitting(false);
        }

        wasVisible = isVisible;
    }

    private void StartEffects()
    {
        foreach (TrailRenderer trail in trails)
        {
            if (trail == null) continue;
            trail.Clear();
            trail.emitting = true;
        }

        foreach (ParticleSystem ps in swingParticles)
        {
            if (ps != null)
                ps.Play();
        }
    }

    private void SetEmitting(bool emitting)
    {
        foreach (TrailRenderer trail in trails)
        {
            if (trail != null)
                trail.emitting = emitting;
        }
    }
}