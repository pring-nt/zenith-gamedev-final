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
    private readonly HashSet<IHittable> hitThisSwing = new HashSet<IHittable>();

    private void Start()
    {
        input = GetComponent<PlayerInput>();
        pm = GetComponent<PlayerMovement>();
        wallRunning = GetComponent<WallRunning>();
        swingTriggerHash = Animator.StringToHash(swingTrigger);
        swingIndexHash = Animator.StringToHash(swingIndexParam);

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
    }

    public void Equip()
    {
        HasSword = true;
        swordVisual.SetActive(true);
    }

    private void Swing()
    {
        nextSwingTime = Time.time + cooldown;

        if (swordAnimator != null)
        {
            int swingIndex = PickSwingIndex();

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
    }

    private void OnSwordCaught()
    {
        activeThrownSword = null;
        State = SwordState.Held;
        swordVisual.SetActive(HasSword);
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

        if (pogoThisSwing)
        {
            pm.Launch(pogoForce);

            if (wallRunning != null)
                wallRunning.ResetWall();
        }
    }

    private void ProcessCollider(Collider col, Vector3 point, bool swingingDown)
    {
        if (col.transform.IsChildOf(transform))
            return;

        IHittable target = col.GetComponentInParent<IHittable>();

        if (target != null && hitThisSwing.Add(target))
        {
            target.OnHit(new HitInfo
            {
                damage = damage,
                point = point,
                direction = cam.forward,
                source = HitSource.Melee
            });
        }

        if (swingingDown && !pm.Grounded && col.GetComponentInParent<PogoTarget>() != null)
            pogoThisSwing = true;
    }
}