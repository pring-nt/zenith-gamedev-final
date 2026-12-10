using UnityEngine;
using UnityEngine.Events;

public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [Header("Player References (Auto-Found If Empty)")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerCamera playerCamera;
    [SerializeField] private WallRunning wallRunning;
    [SerializeField] private SwordController swordController;
    [SerializeField] private Rigidbody playerRb;

    [Header("Respawn Behavior")]
    [SerializeField] private Transform initialSpawnPoint;
    [SerializeField] private bool respawnOnDeath = true;
    [SerializeField] private bool resetTurretsOnFullRespawn = false;

    [Header("Events")]
    public UnityEvent onRespawn;

    private Vector3 fallbackPos;
    private Quaternion fallbackRot;
    private Transform currentSpawnPoint;
    private int highestCheckpointOrder = int.MinValue;
    private bool isRespawning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerStats == null) playerStats = FindAnyObjectByType<PlayerStats>();
        if (playerStats != null)
        {
            if (playerMovement == null) playerMovement = playerStats.GetComponent<PlayerMovement>();
            if (wallRunning == null) wallRunning = playerStats.GetComponent<WallRunning>();
            if (swordController == null) swordController = playerStats.GetComponent<SwordController>();
            if (playerRb == null) playerRb = playerStats.GetComponent<Rigidbody>();
        }
        if (playerCamera == null) playerCamera = FindAnyObjectByType<PlayerCamera>();

        if (playerStats != null)
        {
            fallbackPos = playerStats.transform.position;
            fallbackRot = playerStats.transform.rotation;
        }

        if (initialSpawnPoint != null)
            currentSpawnPoint = initialSpawnPoint;
    }

    private void OnEnable()
    {
        if (respawnOnDeath && playerStats != null)
            playerStats.onDeath.AddListener(HandlePlayerDeath);
    }

    private void OnDisable()
    {
        if (playerStats != null)
            playerStats.onDeath.RemoveListener(HandlePlayerDeath);
    }

    public bool TrySetCheckpoint(Transform spawnPoint, int orderIndex)
    {
        if (spawnPoint == null) return false;
        if (orderIndex < highestCheckpointOrder) return false;

        highestCheckpointOrder = orderIndex;
        currentSpawnPoint = spawnPoint;
        return true;
    }

    public void RespawnPlayer() => RespawnPlayer(true);

    public void RespawnPlayer(bool restoreHealth)
    {
        if (isRespawning || playerStats == null) return;
        isRespawning = true;

        Vector3 targetPos = currentSpawnPoint != null ? currentSpawnPoint.position : fallbackPos;
        Quaternion targetRot = currentSpawnPoint != null ? currentSpawnPoint.rotation : fallbackRot;

        if (wallRunning != null)
            wallRunning.ResetWall();

        if (playerMovement != null)
            playerMovement.ResetMovementState();

        if (playerRb != null)
        {
            playerRb.position = targetPos;
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }
        playerStats.transform.position = targetPos;
        Physics.SyncTransforms();

        if (playerCamera != null)
            playerCamera.SetLookRotation(targetRot.eulerAngles.y, 0f);

        if (swordController != null)
            swordController.RecallSword();

        TurretLaser.ClearAll();

        if (restoreHealth)
        {
            playerStats.ResetStats();

            if (resetTurretsOnFullRespawn)
            {
                foreach (Turret turret in Turret.All)
                {
                    if (turret != null)
                        turret.ResetTurret();
                }
            }
        }

        onRespawn?.Invoke();
        isRespawning = false;
    }

    private void HandlePlayerDeath()
    {
        RespawnPlayer(true);
    }

    public void DisableAutoRespawnOnDeath()
    {
        if (!respawnOnDeath) return;

        respawnOnDeath = false;
        if (playerStats != null)
            playerStats.onDeath.RemoveListener(HandlePlayerDeath);
    }
}