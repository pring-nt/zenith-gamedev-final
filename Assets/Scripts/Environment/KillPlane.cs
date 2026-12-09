using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KillPlane : MonoBehaviour
{
    [SerializeField] private float fallDamage = 0f;
    [SerializeField] private bool restoreHealthOnRespawn = false;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerStats player = other.GetComponentInParent<PlayerStats>();
        if (player == null || player.IsDead) return;

        if (fallDamage > 0f)
        {
            player.TakeDamage(fallDamage);
            if (player.IsDead) return; // PlayerStats.onDeath already triggers full respawn
        }

        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.RespawnPlayer(restoreHealthOnRespawn);
    }
}