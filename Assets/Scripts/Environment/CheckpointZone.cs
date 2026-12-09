using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class CheckpointZone : MonoBehaviour
{
    [Header("Checkpoint")]
    [SerializeField] private int orderIndex = 0;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool oneShot = true;

    [Header("Feedback (Optional)")]
    [SerializeField] private Renderer indicator;
    [SerializeField] private Material inactiveMaterial;
    [SerializeField] private Material activeMaterial;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip activateClip;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

    [Header("Events")]
    public UnityEvent onActivated;

    public bool IsActivated { get; private set; }

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        if (spawnPoint == null)
            spawnPoint = transform;

        UpdateIndicator();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneShot && IsActivated) return;
        if (other.GetComponentInParent<PlayerStats>() == null) return;
        if (CheckpointManager.Instance == null) return;

        if (CheckpointManager.Instance.TrySetCheckpoint(spawnPoint, orderIndex))
        {
            IsActivated = true;
            UpdateIndicator();

            if (audioSource != null && activateClip != null)
                audioSource.PlayOneShot(activateClip, sfxVolume);

            onActivated?.Invoke();
        }
    }

    private void UpdateIndicator()
    {
        if (indicator == null) return;

        Material mat = IsActivated ? activeMaterial : inactiveMaterial;
        if (mat != null)
            indicator.sharedMaterial = mat;
    }

    private void OnDrawGizmosSelected()
    {
        Transform sp = spawnPoint != null ? spawnPoint : transform;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(sp.position, 0.35f);
        Gizmos.DrawRay(sp.position, sp.forward * 1.25f);
    }
}