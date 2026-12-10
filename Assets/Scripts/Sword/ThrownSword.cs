using System;
using System.Collections.Generic;
using UnityEngine;

public class ThrownSword : MonoBehaviour
{
    private enum FlightState
    {
        Flying,
        Returning
    }

    [Header("Visual")]
    [SerializeField] private Transform visual;
    [SerializeField] private ParticleSystem hitSparkPrefab;
    [SerializeField] private Vector3 spinAxis = Vector3.up;
    [SerializeField] private float spinSpeed = 1080f;

    [Header("Catch")]
    [SerializeField] private float catchDistance = 1.25f;
    [SerializeField] private float maxReturnTime = 3f;
    [SerializeField] private Vector3 returnOffset = new Vector3(0f, -0.25f, 0f);

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] hitClips;
    [SerializeField] private AudioClip[] bounceClips;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;
    [SerializeField] private Vector2 pitchRange = new Vector2(0.94f, 1.06f);

    private FlightState state;
    private Transform playerRoot;
    private Transform returnTarget;
    private LayerMask hitMask;

    private float damage;
    private float flySpeed;
    private float returnSpeed;
    private float returnAccel;
    private float maxDistance;
    private float radius;

    private Vector3 flyDirection;
    private float distanceTraveled;
    private float currentReturnSpeed;
    private float returnTimer;
    private Action onCaught;

    private readonly HashSet<IHittable> hitThisThrow = new HashSet<IHittable>();

    public void Launch(
        Transform playerRoot,
        Transform returnTarget,
        Vector3 direction,
        float damage,
        float flySpeed,
        float returnSpeed,
        float returnAccel,
        float maxDistance,
        float radius,
        LayerMask hitMask,
        Action onCaught)
    {
        this.playerRoot = playerRoot;
        this.returnTarget = returnTarget;
        this.flyDirection = direction.normalized;
        this.damage = damage;
        this.flySpeed = flySpeed;
        this.returnSpeed = returnSpeed;
        this.returnAccel = returnAccel;
        this.maxDistance = maxDistance;
        this.radius = radius;
        this.hitMask = hitMask;
        this.onCaught = onCaught;

        state = FlightState.Flying;
        distanceTraveled = 0f;
        currentReturnSpeed = returnSpeed;
        returnTimer = 0f;
        hitThisThrow.Clear();

        // Check anything already overlapping the spawn point (point-blank walls/levers)
        CheckOverlaps(flyDirection);
    }

    private void Update()
    {
        if (visual != null)
            visual.Rotate(spinAxis * spinSpeed * Time.deltaTime, Space.Self);

        if (state == FlightState.Flying)
            UpdateFlying();
        else
            UpdateReturning();
    }

    private void UpdateFlying()
    {
        float step = flySpeed * Time.deltaTime;
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position, radius, flyDirection, step, hitMask, QueryTriggerInteraction.Collide);

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(playerRoot))
                continue;

            bool hitTarget = TryHit(hit.collider, hit.point, flyDirection);

            if (!hit.collider.isTrigger)
            {
                if (!hitTarget)
                    PlayRandom(bounceClips);

                if (hit.distance > 0f)
                    transform.position += flyDirection * Mathf.Max(0f, hit.distance - 0.02f);

                StartReturning();
                return;
            }
        }

        transform.position += flyDirection * step;
        distanceTraveled += step;

        if (distanceTraveled >= maxDistance)
            StartReturning();
    }

    private void UpdateReturning()
    {
        returnTimer += Time.deltaTime;
        if (returnTimer >= maxReturnTime || returnTarget == null)
        {
            Catch();
            return;
        }

        Vector3 targetPos = returnTarget.position + returnOffset;
        Vector3 toTarget = targetPos - transform.position;
        float dist = toTarget.magnitude;

        currentReturnSpeed += returnAccel * Time.deltaTime;
        float step = currentReturnSpeed * Time.deltaTime;

        if (dist <= catchDistance || step >= dist)
        {
            Catch();
            return;
        }

        Vector3 dir = toTarget / dist;

        // Pass through world geometry on return so the sword never gets stuck,
        // while still damaging/triggering unhitted IHittable objects in its path
        RaycastHit[] hits = Physics.SphereCastAll(
            transform.position, radius, dir, step, hitMask, QueryTriggerInteraction.Collide);

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(playerRoot))
                continue;

            TryHit(hit.collider, hit.point, dir);
        }

        transform.position += dir * step;
    }

    private void CheckOverlaps(Vector3 dir)
    {
        Collider[] overlaps = Physics.OverlapSphere(
            transform.position, radius, hitMask, QueryTriggerInteraction.Collide);

        foreach (Collider col in overlaps)
        {
            if (col.transform.IsChildOf(playerRoot))
                continue;

            bool hitTarget = TryHit(col, col.bounds.ClosestPoint(transform.position), dir);

            if (!col.isTrigger)
            {
                if (!hitTarget)
                    PlayRandom(bounceClips);

                StartReturning();
                return;
            }
        }
    }

    private bool TryHit(Collider col, Vector3 point, Vector3 dir)
    {
        IHittable target = col.GetComponentInParent<IHittable>();
        if (target == null || !hitThisThrow.Add(target))
            return false;

        PlayRandom(hitClips);

        if (hitSparkPrefab != null)
        {
            ParticleSystem fx = Instantiate(hitSparkPrefab, point, Quaternion.LookRotation(-dir));
            Destroy(fx.gameObject, 2f);
        }

        target.OnHit(new HitInfo
        {
            damage = damage,
            point = point,
            direction = dir,
            source = HitSource.Thrown
        });

        return true;
    }

    private void PlayRandom(AudioClip[] clips)
    {
        if (audioSource == null || clips == null || clips.Length == 0)
            return;

        AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Length)];
        if (clip == null) return;

        audioSource.pitch = UnityEngine.Random.Range(pitchRange.x, pitchRange.y);
        audioSource.PlayOneShot(clip, sfxVolume);
    }

    private void StartReturning()
    {
        state = FlightState.Returning;
        currentReturnSpeed = returnSpeed;
        returnTimer = 0f;
    }

    private void Catch()
    {
        onCaught?.Invoke();
        Destroy(gameObject);
    }
}