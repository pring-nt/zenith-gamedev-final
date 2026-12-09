using UnityEngine;

[RequireComponent(typeof(Collider))]
public class SpikeHazard : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private bool respawnAtCheckpoint = true;
    [SerializeField] private float retriggerCooldown = 0.4f;

    [Header("Knockback (When Not Respawning)")]
    [SerializeField] private float knockbackUpForce = 12f;

    private float nextTriggerTime;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other) => TryDamage(other);
    private void OnTriggerStay(Collider other) => TryDamage(other);

    private void TryDamage(Collider other)
    {
        if (Time.time < nextTriggerTime) return;

        PlayerStats player = other.GetComponentInParent<PlayerStats>();
        if (player == null || player.IsDead) return;

        nextTriggerTime = Time.time + retriggerCooldown;

        if (damage > 0f)
            player.TakeDamage(damage);

        if (player.IsDead) return; // onDeath handles full respawn

        if (respawnAtCheckpoint && CheckpointManager.Instance != null)
        {
            CheckpointManager.Instance.RespawnPlayer(restoreHealth: false);
        }
        else if (knockbackUpForce > 0f)
        {
            PlayerMovement pm = player.GetComponent<PlayerMovement>();
            if (pm != null)
                pm.Launch(knockbackUpForce);
        }
    }
}