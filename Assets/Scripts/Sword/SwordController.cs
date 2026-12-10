using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerInput), typeof(PlayerMovement))]
public class SwordController : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public GameObject swordVisual;
    public Animator swordAnimator;
    public SwordVFX swordVFX;
    public SwordAudio swordAudio;

    [Header("Animation")]
    public string swingTrigger = "Swing";
    public string swingIndexParam = "SwingIndex";
    public int swingVariants = 2;
    public int pogoSwingIndex = 2;
    public bool randomizeSwing = true;

    private bool IsSwingingDown => Vector3.Dot(cam.forward, Vector3.down) >= pogoMinDownDot;

    private int swingTriggerHash;
    private int swingIndexHash;
    private int currentSwingIndex;

    [Header("Feedback")]
    public float meleeHitStop = 0.045f;
    public float pogoHitStop = 0.05f;
    public float parryHitStop = 0.08f;
    public ParticleSystem hitSparkPrefab;
    public ParticleSystem pogoSparkPrefab;

    private PlayerCamera playerCam;

    [Header("Melee")]
    public float damage = 25f;
    public float range = 2.5f;
    public float radius = 1f;
    public float cooldown = 0.35f;
    public LayerMask hitMask = ~0;

    [Header("Throw")]
    public ThrownSword thrownSwordPrefab;
    public float throwDamage = 35f;
    public float throwSpeed = 40f;
    public float returnSpeed = 45f;
    public float returnAcceleration = 25f;
    public float maxThrowDistance = 25f;
    public float throwRadius = 0.45f;
    public float throwSpawnOffset = 0.6f;

    private ThrownSword activeThrownSword;

    [Header("Parry")]
    public float parryWindow = 0.22f;
    public float parryCooldown = 0.55f;
    public float parryRange = 3.5f;
    public float parryMinDot = 0.2f;
    public float parriedLaserSpeed = 75f;
    public float parriedLaserDamage = 100f;
    public string parryTrigger = "";
    public UnityEngine.Events.UnityEvent onParrySuccess;

    private float parryActiveUntil;
    private float nextParryTime;
    private int parryTriggerHash;
    private float nextParryFeedbackTime;

    public bool IsParrying => Time.time <= parryActiveUntil;

    public enum SwordState
    {
        Held,
        Flying
    }
    public SwordState State { get; private set; } = SwordState.Held;

    [Header("Pogo")]
    public float pogoForce = 18f;
    public float pogoMinDownDot = 0.6f;

    public bool HasSword { get; private set; }

    private PlayerInput input;
    private PlayerMovement pm;
    private WallRunning wallRunning;
    private float nextSwingTime;
    private bool pogoThisSwing;
    private Vector3 lastPogoPoint;
    private readonly HashSet<IHittable> hitThisSwing = new HashSet<IHittable>();

    private void Start()
    {
        if (cam != null)
            playerCam = cam.GetComponent<PlayerCamera>();
        if (swordAudio == null)
            swordAudio = GetComponentInChildren<SwordAudio>();
        input = GetComponent<PlayerInput>();
        pm = GetComponent<PlayerMovement>();
        wallRunning = GetComponent<WallRunning>();
        swingTriggerHash = Animator.StringToHash(swingTrigger);
        swingIndexHash = Animator.StringToHash(swingIndexParam);
        if (!string.IsNullOrEmpty(parryTrigger))
            parryTriggerHash = Animator.StringToHash(parryTrigger);

        swordVisual.SetActive(HasSword);
    }

    private void Update()
    {
        if (!HasSword || State != SwordState.Held)
            return;

        if (input.AttackPressed && Time.time >= nextSwingTime)
            Swing();
        else if (input.ThrowPressed && Time.time >= nextSwingTime)
            Throw();
        else if (input.ParryPressed && Time.time >= nextParryTime && Time.time >= nextSwingTime)
            StartParry();

        if (IsParrying)
            CheckActiveParry();
    }

    public void Equip()
    {
        HasSword = true;
        swordVisual.SetActive(true);
    }

    private void Swing()
    {
        nextSwingTime = Time.time + cooldown;
        int swingIndex = PickSwingIndex();

        if (swordAudio != null)
            swordAudio.PlaySwing();

        if (playerCam != null)
            playerCam.DoSwingBob(swingIndex);

        if (swordAnimator != null)
        {
            swordAnimator.SetInteger(swingIndexHash, swingIndex);
            swordAnimator.ResetTrigger(swingTriggerHash);
            swordAnimator.SetTrigger(swingTriggerHash);

            if (swordVFX != null)
                swordVFX.OnSwingTriggered();
        }
        else
        {
            ApplyHit();
        }
    }

    private void Throw()
    {
        if (thrownSwordPrefab == null)
            return;

        State = SwordState.Flying;
        swordVisual.SetActive(false);

        Vector3 spawnPos = cam.position + cam.forward * throwSpawnOffset;
        activeThrownSword = Instantiate(thrownSwordPrefab, spawnPos, Quaternion.LookRotation(cam.forward));
        activeThrownSword.Launch(
            transform,
            cam,
            cam.forward,
            throwDamage,
            throwSpeed,
            returnSpeed,
            returnAcceleration,
            maxThrowDistance,
            throwRadius,
            hitMask,
            OnSwordCaught);
        if (swordAudio != null)
            swordAudio.PlayThrow();
    }

    private void OnSwordCaught()
    {
        activeThrownSword = null;
        State = SwordState.Held;
        swordVisual.SetActive(HasSword);
        if (swordAudio != null)
            swordAudio.PlayCatch();
    }

    private void OnDisable()
    {
        if (activeThrownSword != null)
        {
            Destroy(activeThrownSword.gameObject);
            activeThrownSword = null;
        }

        State = SwordState.Held;
    }

    private void StartParry()
    {
        parryActiveUntil = Time.time + parryWindow;
        nextParryTime = Time.time + parryCooldown;
        nextSwingTime = Mathf.Max(nextSwingTime, Time.time + parryWindow);
        if (swordAudio != null)
            swordAudio.PlayParryAttempt();

        if (swordAnimator != null && !string.IsNullOrEmpty(parryTrigger))
        {
            swordAnimator.ResetTrigger(parryTriggerHash);
            swordAnimator.SetTrigger(parryTriggerHash);
        }
    }

    private void CheckActiveParry()
    {
        for (int i = TurretLaser.Active.Count - 1; i >= 0; i--)
        {
            TurretLaser laser = TurretLaser.Active[i];
            if (laser == null || laser.IsParried) continue;

            Vector3 toLaser = laser.transform.position - cam.position;
            if (toLaser.sqrMagnitude > parryRange * parryRange) continue;

            bool inCone = toLaser.sqrMagnitude < 0.0001f
                || Vector3.Dot(cam.forward, toLaser.normalized) >= parryMinDot;

            if (inCone && TryConsumeParry())
                ApplyParryToLaser(laser);
        }
    }

    public bool TryConsumeParry()
    {
        if (!IsParrying) return false;

        nextParryTime = 0f; // instant recovery on successful parry

        if (Time.unscaledTime >= nextParryFeedbackTime)
        {
            nextParryFeedbackTime = Time.unscaledTime + 0.08f;
            onParrySuccess?.Invoke();

            if (swordAudio != null)
                swordAudio.PlayParrySuccess();

            if (playerCam != null)
                playerCam.DoParrySuccessKick();

            HitStop.Play(parryHitStop);
        }

        return true;
    }

    public void ApplyParryToLaser(TurretLaser laser)
    {
        laser.Parry(parriedLaserSpeed, parriedLaserDamage);
    }

    private int PickSwingIndex()
    {
        if (pogoSwingIndex >= 0 && !pm.Grounded && IsSwingingDown)
            return pogoSwingIndex;

        if (swingVariants <= 1)
            return 0;

        if (randomizeSwing)
            return Random.Range(0, swingVariants);

        int index = currentSwingIndex;
        currentSwingIndex = (currentSwingIndex + 1) % swingVariants;
        return index;
    }

    public void ApplyHit()
    {
        bool swingingDown = IsSwingingDown;

        hitThisSwing.Clear();
        pogoThisSwing = false;

        foreach (RaycastHit hit in Physics.SphereCastAll(cam.position, radius, cam.forward, range, hitMask, QueryTriggerInteraction.Collide))
            ProcessCollider(hit.collider, hit.point, swingingDown);

        // a sweep misses anything already overlapping its starting sphere, so check that spot directly
        foreach (Collider overlap in Physics.OverlapSphere(cam.position, radius, hitMask, QueryTriggerInteraction.Collide))
            ProcessCollider(overlap, overlap.bounds.ClosestPoint(cam.position), swingingDown);

        if (hitThisSwing.Count > 0)
        {
            if (swordAudio != null)
                swordAudio.PlayMeleeHit();

            if (playerCam != null)
                playerCam.DoHitKick();

            HitStop.Play(meleeHitStop);
        }

        if (pogoThisSwing)
        {
            pm.Launch(pogoForce);

            if (wallRunning != null)
                wallRunning.ResetWall();

            if (swordAudio != null)
                swordAudio.PlayPogo();

            if (playerCam != null)
                playerCam.DoPogoBob();

            ParticleSystem fxPrefab = pogoSparkPrefab != null ? pogoSparkPrefab : hitSparkPrefab;
            if (fxPrefab != null)
            {
                ParticleSystem fx = Instantiate(fxPrefab, lastPogoPoint, Quaternion.LookRotation(Vector3.up));
                Destroy(fx.gameObject, 2f);
            }

            HitStop.Play(pogoHitStop);
        }
    }

    private void ProcessCollider(Collider col, Vector3 point, bool swingingDown)
    {
        if (col.transform.IsChildOf(transform))
            return;

        IHittable target = col.GetComponentInParent<IHittable>();

        if (target != null && hitThisSwing.Add(target))
        {
            if (hitSparkPrefab != null)
            {
                ParticleSystem fx = Instantiate(hitSparkPrefab, point, Quaternion.LookRotation(-cam.forward));
                Destroy(fx.gameObject, 2f);
            }

            target.OnHit(new HitInfo
            {
                damage = damage,
                point = point,
                direction = cam.forward,
                source = HitSource.Melee
            });
        }

        if (swingingDown && !pm.Grounded && col.GetComponentInParent<PogoTarget>() != null)
        {
            pogoThisSwing = true;
            lastPogoPoint = point;
        }
    }

    public void RecallSword()
    {
        if (activeThrownSword != null)
        {
            Destroy(activeThrownSword.gameObject);
            activeThrownSword = null;
        }

        State = SwordState.Held;
        parryActiveUntil = 0f;
        nextParryTime = 0f;
        nextSwingTime = 0f;

        if (swordVisual != null)
            swordVisual.SetActive(HasSword);
    }

    public void Unequip()
    {
        RecallSword();
        HasSword = false;

        if (swordVisual != null)
            swordVisual.SetActive(false);
    }
}