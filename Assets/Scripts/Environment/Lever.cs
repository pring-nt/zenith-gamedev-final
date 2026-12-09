using UnityEngine;
using UnityEngine.Events;

public class Lever : MonoBehaviour, IHittable
{
    [Header("Behavior")]
    public bool oneShot = true;
    public bool acceptMelee = true;
    public bool acceptThrown = true;
    public float retriggerCooldown = 0.25f;

    [Header("Visual Feedback (Optional)")]
    public Transform handle;
    public Vector3 activeLocalEuler = new Vector3(-45f, 0f, 0f);
    public float handleSpeed = 12f;

    public Renderer indicator;
    public Material inactiveMaterial;
    public Material activeMaterial;

    [Header("Events")]
    public UnityEvent onActivated;
    public UnityEvent onDeactivated;
    public UnityEvent<bool> onStateChanged;

    public bool IsActive { get; private set; }

    private Quaternion inactiveRot;
    private Quaternion activeRot;
    private float nextHitTime;

    private void Awake()
    {
        if (handle != null)
        {
            inactiveRot = handle.localRotation;
            activeRot = inactiveRot * Quaternion.Euler(activeLocalEuler);
        }

        UpdateIndicator();
    }

    private void Update()
    {
        if (handle == null) return;

        Quaternion target = IsActive ? activeRot : inactiveRot;
        handle.localRotation = Quaternion.Slerp(handle.localRotation, target, handleSpeed * Time.deltaTime);
    }

    public void OnHit(HitInfo hit)
    {
        if (hit.source == HitSource.Melee && !acceptMelee) return;
        if (hit.source == HitSource.Thrown && !acceptThrown) return;
        if (oneShot && IsActive) return;
        if (Time.time < nextHitTime) return;

        nextHitTime = Time.time + retriggerCooldown;
        SetActive(!IsActive);
    }

    public void SetActive(bool active)
    {
        if (IsActive == active) return;

        IsActive = active;
        UpdateIndicator();

        if (IsActive)
            onActivated?.Invoke();
        else
            onDeactivated?.Invoke();

        onStateChanged?.Invoke(IsActive);
    }

    private void UpdateIndicator()
    {
        if (indicator == null) return;

        Material mat = IsActive ? activeMaterial : inactiveMaterial;
        if (mat != null)
            indicator.sharedMaterial = mat;
    }
}