using System;
using System.Collections.Generic;
using UnityEngine;

public class TurretLaser : MonoBehaviour
{
    public static readonly List<TurretLaser> Active = new List<TurretLaser>();

    [Header("Settings")]
    [SerializeField] private float radius = 0.2f;
    [SerializeField] private float maxLifetime = 5f;

    [Header("Visuals (Optional)")]
    [SerializeField] private Renderer laserRenderer;
    [SerializeField] private Material hostileMaterial;
    [SerializeField] private Material parriedMaterial;
    [SerializeField] private TrailRenderer laserTrail;
    [SerializeField] private Material hostileTrailMaterial;
    [SerializeField] private Material parriedTrailMaterial;

    public bool IsParried { get; private set; }

    private Turret owner;
    private Transform ownerTarget;
    private Transform playerRoot;
    private LayerMask hitMask;

    private Vector3 direction;
    private float speed;
    private float damage;
    private float lifetimeTimer;

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    public void Launch(
        Turret owner,
        Transform ownerTarget,
        Transform playerRoot,
        Vector3 direction,
        float speed,
        float damage,
        LayerMask hitMask)
    {
        this.owner = owner;
        this.ownerTarget = ownerTarget;
        this.playerRoot = playerRoot;
        this.direction = direction.normalized;
        this.speed = speed;
        this.damage = damage;
        this.hitMask = hitMask;

        IsParried = false;
        lifetimeTimer = 0f;

        transform.forward = this.direction;

        if (laserRenderer != null && hostileMaterial != null)
            laserRenderer.sharedMaterial = hostileMaterial;

        if (laserTrail != null)
        {
            laserTrail.Clear();
            laserTrail.emitting = true;

            if (hostileTrailMaterial != null)
                laserTrail.sharedMaterial = hostileTrailMaterial;
        }
    }

    public void Parry(float returnSpeed, float returnDamage)
    {
        if (IsParried) return;

        IsParried = true;
        speed = returnSpeed;
        damage = returnDamage;
        lifetimeTimer = 0f;

        if (ownerTarget != null)
            direction = (ownerTarget.position - transform.position).normalized;
        else
            direction = -direction;

        transform.forward = direction;

        if (laserRenderer != null && parriedMaterial != null)
            laserRenderer.sharedMaterial = parriedMaterial;

        if (laserTrail != null && parriedTrailMaterial != null)
            laserTrail.sharedMaterial = parriedTrailMaterial;
    }

    private void Update()
    {
        lifetimeTimer += Time.deltaTime;
        if (lifetimeTimer >= maxLifetime)
        {
            DestroyLaser();
            return;
        }

        if (IsParried)
            UpdateParried();
        else
            UpdateHostile();
    }

    private void UpdateHostile()
    {
        float step = speed * Time.deltaTime;
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position, radius, direction, step, hitMask, QueryTriggerInteraction.Ignore);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (owner != null && hit.collider.transform.IsChildOf(owner.transform))
                continue;

            if (playerRoot != null && hit.collider.transform.IsChildOf(playerRoot))
            {
                SwordController sword = playerRoot.GetComponent<SwordController>();
                if (sword != null && sword.TryConsumeParry())
                {
                    sword.ApplyParryToLaser(this);
                    return;
                }

                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                damageable?.TakeDamage(damage);
                DestroyLaser();
                return;
            }

            // Hit world geometry
            DestroyLaser();
            return;
        }

        transform.position += direction * step;
    }

    private void UpdateParried()
    {
        if (owner == null || !owner.gameObject.activeInHierarchy)
        {
            DestroyLaser();
            return;
        }

        Vector3 targetPos = ownerTarget != null ? ownerTarget.position : owner.transform.position;
        Vector3 toTarget = targetPos - transform.position;
        float dist = toTarget.magnitude;
        float step = speed * Time.deltaTime;

        if (dist > 0.001f)
        {
            direction = toTarget / dist;
            transform.forward = direction;
        }

        if (dist <= step + 0.5f)
        {
            owner.OnHit(new HitInfo
            {
                damage = damage,
                point = targetPos,
                direction = direction,
                source = HitSource.Parried
            });
            DestroyLaser();
            return;
        }

        transform.position += direction * step;
    }

    public static void ClearAll()
    {
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            TurretLaser laser = Active[i];
            if (laser != null)
                laser.DestroyLaser();
        }
    }

    private void DestroyLaser()
    {
        if (laserTrail != null)
        {
            laserTrail.emitting = false;
            laserTrail.transform.SetParent(null);
            Destroy(laserTrail.gameObject, laserTrail.time);
        }

        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}