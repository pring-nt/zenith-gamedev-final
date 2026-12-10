using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Turret : MonoBehaviour, IHittable
{
    public static readonly List<Turret> All = new List<Turret>();

    private enum FireState
    {
        Idle,
        Charging,
        Locked
    }

    [Header("Health")]
    public float maxHealth = 50f;
    public UnityEvent onDamaged;
    public UnityEvent onDestroyed;

    [Header("VFX (Optional)")]
    [SerializeField] private ParticleSystem destroyedVfxPrefab;
    [SerializeField] private float destroyedVfxLifetime = 3f;

    [Header("Targeting")]
    public Transform turretHead;
    public Transform muzzle;
    public float detectionRange = 30f;
    public float turnSpeed = 8f;
    public Vector3 playerAimOffset = Vector3.zero;
    public LayerMask lineOfSightMask = ~0;
    [Tooltip("Random delay range (seconds) after first spotting the player before tracking and charging.")]
    public float minStartDelay = 0f;
    public float maxStartDelay = 1.2f;
    [Tooltip("Minimum delay before charging again after losing and regaining line of sight.")]
    public float reacquireDelay = 0.25f;

    [Header("Attack")]
    public TurretLaser laserPrefab;
    public float fireInterval = 2f;
    public float chargeDuration = 1.1f;
    public float aimLockDuration = 0.35f;
    public float laserSpeed = 50f;
    public float laserDamage = 20f;

    [Header("Telegraph Line (Optional)")]
    public LineRenderer sightLine;
    public Color trackingColor = new Color(1f, 0.2f, 0.2f, 0.4f);
    public Color fireFlashColor = Color.white;

    [Header("Audio (Optional)")]
    public AudioSource audioSource;
    public AudioSource chargeAudioSource;
    public AudioClip chargeClip;
    public AudioClip lockFlashClip;
    public AudioClip fireClip;
    public AudioClip hitClip;
    public AudioClip destroyedClip;
    public bool stopChargeAudioOnLock = true;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;

    private float currentHealth;
    private Transform playerRoot;
    private Collider playerCollider;
    private FireState fireState;
    private float cooldownTimer;
    private float stateTimer;
    private Vector3 lockedAimPos;

    private Quaternion initialHeadLocalRot;

    private float startDelayTimer;
    private bool hasStartedTargeting;

    private void RollStartDelay()
    {
        startDelayTimer = Random.Range(minStartDelay, Mathf.Max(minStartDelay, maxStartDelay));
        hasStartedTargeting = false;
    }

    private void Awake()
    {
        if (!All.Contains(this))
            All.Add(this);

        currentHealth = maxHealth;
        RollStartDelay();

        if (turretHead != null)
            initialHeadLocalRot = turretHead.localRotation;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (chargeAudioSource != null)
        {
            chargeAudioSource.loop = true;
            chargeAudioSource.playOnAwake = false;
        }

        if (sightLine != null)
            sightLine.enabled = false;
    }

    public void ResetTurret()
    {
        currentHealth = maxHealth;
        cooldownTimer = 0f;
        stateTimer = 0f;
        RollStartDelay();
        CancelCharge();

        if (turretHead != null)
            turretHead.localRotation = initialHeadLocalRot;

        gameObject.SetActive(true);
    }

    private void Start()
    {
        PlayerStats player = FindAnyObjectByType<PlayerStats>();
        if (player != null)
        {
            playerRoot = player.transform;

            PlayerStance stance = player.GetComponent<PlayerStance>();
            playerCollider = stance != null && stance.capsule != null
                ? stance.capsule
                : player.GetComponentInChildren<CapsuleCollider>();
        }
    }

    private void Update()
    {
        if (playerRoot == null) return;

        Vector3 aimTarget = GetAimTarget();
        if (!CanSeePlayer(aimTarget))
        {
            CancelCharge(lostSight: true);
            return;
        }

        if (!hasStartedTargeting)
        {
            startDelayTimer -= Time.deltaTime;
            if (startDelayTimer > 0f)
                return;

            hasStartedTargeting = true;
        }

        switch (fireState)
        {
            case FireState.Idle:
                RotateToward(aimTarget);
                cooldownTimer -= Time.deltaTime;

                if (cooldownTimer <= 0f)
                {
                    fireState = FireState.Charging;
                    stateTimer = chargeDuration;
                    StartChargeAudio();
                }
                break;

            case FireState.Charging:
                lockedAimPos = aimTarget;
                RotateToward(lockedAimPos);
                UpdateSightLine(false);

                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    EnterLockState();
                break;

            case FireState.Locked:
                UpdateSightLine(true);

                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    Fire();
                break;
        }
    }

    private void EnterLockState()
    {
        fireState = FireState.Locked;
        stateTimer = aimLockDuration;

        if (stopChargeAudioOnLock)
            StopChargeAudio();

        PlaySfx(lockFlashClip);
    }

    private Vector3 GetAimTarget()
    {
        Vector3 basePos = playerCollider != null ? playerCollider.bounds.center : playerRoot.position;
        return basePos + playerAimOffset;
    }

    private bool CanSeePlayer(Vector3 aimPos)
    {
        Vector3 origin = muzzle != null ? muzzle.position : transform.position;
        Vector3 toPlayer = aimPos - origin;

        if (toPlayer.sqrMagnitude > detectionRange * detectionRange)
            return false;

        if (Physics.Linecast(origin, aimPos, out RaycastHit hit, lineOfSightMask, QueryTriggerInteraction.Ignore))
            return hit.collider.transform.IsChildOf(playerRoot) || hit.collider.transform.IsChildOf(transform);

        return true;
    }

    private void RotateToward(Vector3 targetPos)
    {
        if (turretHead == null) return;

        Vector3 dir = targetPos - turretHead.position;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir);
        turretHead.rotation = Quaternion.Slerp(turretHead.rotation, targetRot, turnSpeed * Time.deltaTime);
    }

    private void UpdateSightLine(bool aboutToFire)
    {
        if (sightLine == null || muzzle == null) return;

        sightLine.enabled = true;
        sightLine.SetPosition(0, muzzle.position);
        sightLine.SetPosition(1, lockedAimPos);

        Color c = aboutToFire ? fireFlashColor : trackingColor;
        sightLine.startColor = c;
        sightLine.endColor = c;
    }

    private void Fire()
    {
        fireState = FireState.Idle;
        cooldownTimer = fireInterval;
        StopChargeAudio();

        if (sightLine != null)
            sightLine.enabled = false;

        PlaySfx(fireClip);

        if (laserPrefab == null || muzzle == null) return;

        Vector3 dir = (lockedAimPos - muzzle.position).normalized;
        TurretLaser laser = Instantiate(laserPrefab, muzzle.position, Quaternion.LookRotation(dir));
        Transform returnTarget = turretHead != null ? turretHead : transform;
        laser.Launch(this, returnTarget, playerRoot, dir, laserSpeed, laserDamage, lineOfSightMask);
    }

    private void CancelCharge(bool lostSight = false)
    {
        if (fireState != FireState.Idle && lostSight && reacquireDelay > 0f)
            cooldownTimer = Mathf.Max(cooldownTimer, reacquireDelay);

        fireState = FireState.Idle;
        StopChargeAudio();

        if (sightLine != null)
            sightLine.enabled = false;
    }

    private void OnDisable()
    {
        CancelCharge();
    }

    public void OnHit(HitInfo hit)
    {
        if (currentHealth <= 0f) return;

        currentHealth -= hit.damage;
        PlaySfx(hitClip);
        onDamaged?.Invoke();

        if (currentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        CancelCharge();

        if (destroyedClip != null)
            AudioSource.PlayClipAtPoint(destroyedClip, transform.position, sfxVolume + 0.3f);

        if (destroyedVfxPrefab != null)
        {
            Vector3 vfxPos = turretHead != null ? turretHead.position : transform.position;
            ParticleSystem vfx = Instantiate(destroyedVfxPrefab, vfxPos, Quaternion.identity);
            Destroy(vfx.gameObject, destroyedVfxLifetime);
        }

        onDestroyed?.Invoke();
        gameObject.SetActive(false);
    }

    private void PlaySfx(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip, sfxVolume);
    }

    private void StartChargeAudio()
    {
        if (chargeAudioSource == null || chargeClip == null) return;

        chargeAudioSource.clip = chargeClip;
        chargeAudioSource.volume = sfxVolume;
        chargeAudioSource.loop = true;
        chargeAudioSource.Play();
    }

    private void StopChargeAudio()
    {
        if (chargeAudioSource != null && chargeAudioSource.isPlaying)
            chargeAudioSource.Stop();
    }

    private void OnDestroy()
    {
        All.Remove(this);
    }
}