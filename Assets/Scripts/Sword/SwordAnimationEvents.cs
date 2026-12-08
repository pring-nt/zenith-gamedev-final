using UnityEngine;

public class SwordAnimationEvents : MonoBehaviour
{
    [SerializeField] private SwordController swordController;
    [SerializeField] private TrailRenderer swordTrail;

    private void Awake()
    {
        if (swordController == null)
            swordController = GetComponentInParent<SwordController>();
    }

    public void OnSwingStrike()
    {
        if (swordController != null)
            swordController.ApplyHit();
    }

    public void OnTrailStart()
    {
        if (swordTrail == null) return;

        swordTrail.Clear();
        swordTrail.emitting = true;
    }

    public void OnTrailEnd()
    {
        if (swordTrail == null) return;

        swordTrail.emitting = false;
    }
}