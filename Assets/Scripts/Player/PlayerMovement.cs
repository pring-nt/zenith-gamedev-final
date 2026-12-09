using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody), typeof(PlayerInput), typeof(PlayerStance))]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    public Transform orientation;
    public PlayerCamera cam;

    [Header("Movement")]
    public float moveSpeed;
    public float walkSpeed;
    public float sprintSpeed;
    public float slideSpeed;
    public float wallrunSpeed;

    private float desiredMoveSpeed;
    private float lastDesiredMoveSpeed;

    public float groundDrag;

    [Header("Momentum")]
    public float speedIncreaseMultiplier = 1.5f;
    public float slopeIncreaseMultiplier = 2.5f;

    [Header("Air Boost")]
    public float boostDecay = 20f;
    private float boostCap;

    [Header("Sprinting")]
    public bool toggleSprint = false;
    private bool sprintToggled;
    private bool isSprinting;

    [Header("Camera FOV")]
    public float normalFov = 60f;
    public float sprintFov = 90f;
    public float speedBuffFovBonus = 10f;
    private float targetFov;

    [Header("Jumping")]
    public float jumpForce;
    public float jumpCooldown;
    public float airMultiplier;
    private bool readyToJump;
    public event System.Action OnJumped;

    [Header("Crouching")]
    public float crouchSpeed;
    public float crouchYScale;

    [Header("Ground Check")]
    public float playerHeight;
    public float groundCheckRadius = 0.4f;
    public float groundCheckDistance = 0.2f;
    public LayerMask whatIsGround;
    private bool grounded;
    public bool Grounded => grounded;

    [Header("Gravity")]
    public float gravityMultiplier = 2.5f;

    [Header("Slope Handling")]
    public float maxSlopeAngle;
    public float slopeGravityScale = 1f;
    public float uphillGravityScale = 0.3f;
    public float slopeStickForce = 80f;
    private RaycastHit slopeHit;
    private bool exitingSlope;

    private float horizontalInput;
    private float verticalInput;

    private PlayerInput input;
    private PlayerStance stance;
    private PlayerStats stats;
    private float SpeedMultiplier => stats != null ? stats.SpeedMultiplier : 1f;
    private float EffectiveSpeed => moveSpeed * SpeedMultiplier;

    Vector3 moveDirection;

    Rigidbody rb;

    private Coroutine speedLerpRoutine;

    public MovementState state;
    private MovementState lastState;

    public enum MovementState
    {
        walking,
        sprinting,
        crouching,
        sliding,
        air,
        wallrunning,
    }

    public bool sliding;
    public bool crouching;
    public bool wallrunning;

    private float sprintFovOffset;
    private bool fovInitialized;

    public float CurrentSprintFov => sprintFov + (SpeedMultiplier > 1f ? speedBuffFovBonus : 0f);

    private void Awake()
    {
        InitializeFovOffset();
    }

    private void InitializeFovOffset()
    {
        if (fovInitialized) return;
        sprintFovOffset = sprintFov - normalFov;
        fovInitialized = true;
    }

    public void SetBaseFov(float baseFov)
    {
        InitializeFovOffset();
        normalFov = baseFov;
        sprintFov = baseFov + sprintFovOffset;
        targetFov = -1f; // force UpdateFov to reapply

        if (cam == null) return;

        if (state == MovementState.wallrunning)
            cam.DoFov(CurrentSprintFov);
        else if (state == MovementState.air)
            cam.DoFov((isSprinting || sliding ? sprintFov : normalFov) + (SpeedMultiplier > 1f ? speedBuffFovBonus : 0f));
        else
            UpdateFov();
    }

    public void ResetMovementState()
    {
        StopSpeedLerp();
        CancelInvoke(nameof(ResetJump));
        readyToJump = true;
        exitingSlope = false;
        boostCap = 0f;
        sprintToggled = false;
        isSprinting = false;

        if (crouching)
            StopCrouch();

        if (sliding)
        {
            sliding = false;
            stance.SetStance(1f);
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void Start()
    {
        input = GetComponent<PlayerInput>();
        stance = GetComponent<PlayerStance>();
        stats = GetComponent<PlayerStats>();
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        readyToJump = true;

        targetFov = normalFov;
        cam.DoFov(normalFov);
    }

    private void Update()
    {
        CheckGround();
        MyInput();
        DecayBoostCap();
        SpeedControl();
        StateHandler();

        if (grounded && !sliding)
            rb.linearDamping = groundDrag;
        else
            rb.linearDamping = 0;
    }

    private void FixedUpdate()
    {
        MovePlayer();
        ApplyGravityModifiers();
    }

    private void CheckGround()
    {
        // cast from the center so the sphere's bottom ends just below the feet
        float castDistance = playerHeight * 0.5f - groundCheckRadius + groundCheckDistance;

        bool hit = Physics.SphereCast(transform.position, groundCheckRadius, Vector3.down, out slopeHit,
            castDistance, whatIsGround, QueryTriggerInteraction.Ignore);

        // walls and surfaces too steep to stand on don't count as ground
        grounded = hit && Vector3.Angle(Vector3.up, slopeHit.normal) <= maxSlopeAngle;
    }

    private void MyInput()
    {
        horizontalInput = input.Move.x;
        verticalInput = input.Move.y;

        bool moving = input.Move != Vector2.zero;

        if (input.JumpHeld && readyToJump && grounded)
        {
            readyToJump = false;
            Jump();
            Invoke(nameof(ResetJump), jumpCooldown);
        }

        // moving + crouch key = slide (handled by Sliding), standing still = crouch
        if (input.CrouchPressed && !moving && !sliding)
            StartCrouch();

        if (crouching && !input.CrouchHeld)
            StopCrouch();

        if (toggleSprint)
        {
            if (input.SprintPressed && !wallrunning)
                sprintToggled = !sprintToggled;

            if (!moving)
                sprintToggled = false;

            isSprinting = sprintToggled;
        }
        else
        {
            isSprinting = input.SprintHeld;
        }
    }

    public void StartCrouch()
    {
        if (crouching) return;

        crouching = true;
        stance.SetStance(crouchYScale);

        if (grounded)
            rb.AddForce(Vector3.down * 5f, ForceMode.Impulse);
    }

    public void StopCrouch()
    {
        if (!crouching) return;

        crouching = false;
        stance.SetStance(1f);
    }

    private void StateHandler()
    {
        if (wallrunning)
        {
            state = MovementState.wallrunning;
            desiredMoveSpeed = wallrunSpeed;
        }
        else if (sliding)
        {
            state = MovementState.sliding;

            if (OnSlope() && rb.linearVelocity.y < 0.1f)
            {
                desiredMoveSpeed = slideSpeed;
            }
            else
            {
                // real velocity already includes the speed multiplier, so convert it back to base speed
                Vector3 velocity = rb.linearVelocity;
                float measuredSpeed = OnSlope() ? velocity.magnitude : new Vector3(velocity.x, 0f, velocity.z).magnitude;
                float currentSpeed = measuredSpeed / SpeedMultiplier;
                desiredMoveSpeed = Mathf.Clamp(currentSpeed, walkSpeed, slideSpeed);
            }
        }
        else if (crouching)
        {
            state = MovementState.crouching;
            desiredMoveSpeed = crouchSpeed;
        }
        else if (grounded && isSprinting)
        {
            state = MovementState.sprinting;
            desiredMoveSpeed = sprintSpeed;
        }
        else if (grounded)
        {
            state = MovementState.walking;
            desiredMoveSpeed = walkSpeed;
        }
        else
        {
            state = MovementState.air;
        }

        // only slide-related speed changes ease; everything else snaps
        bool keepMomentum = state == MovementState.sliding || lastState == MovementState.sliding;
        bool desiredChanged = !Mathf.Approximately(desiredMoveSpeed, lastDesiredMoveSpeed);

        if (keepMomentum && Mathf.Abs(desiredMoveSpeed - lastDesiredMoveSpeed) > 4f && moveSpeed != 0)
        {
            StopSpeedLerp();
            speedLerpRoutine = StartCoroutine(SmoothlyLerpMoveSpeed());
        }
        else
        {
            if (desiredChanged)
                StopSpeedLerp();

            moveSpeed = desiredMoveSpeed;
        }

        UpdateFov();

        lastDesiredMoveSpeed = desiredMoveSpeed;
        lastState = state;
    }

    private void UpdateFov()
    {
        // WallRunning controls the FOV during a wall run; clearing targetFov forces a reapply afterwards
        if (state == MovementState.wallrunning)
        {
            targetFov = 0f;
            return;
        }

        // keep whatever FOV we had while airborne so jumping mid-sprint doesn't snap it back
        if (state == MovementState.air)
            return;

        float fov = state == MovementState.sprinting || state == MovementState.sliding ? sprintFov : normalFov;

        if (SpeedMultiplier > 1f)
            fov += speedBuffFovBonus;

        if (!Mathf.Approximately(fov, targetFov))
        {
            targetFov = fov;
            cam.DoFov(fov);
        }
    }

    private void StopSpeedLerp()
    {
        if (speedLerpRoutine == null) return;

        StopCoroutine(speedLerpRoutine);
        speedLerpRoutine = null;
    }

    private IEnumerator SmoothlyLerpMoveSpeed()
    {
        float time = 0;
        float difference = Mathf.Abs(desiredMoveSpeed - moveSpeed);
        float startValue = moveSpeed;

        while (time < difference)
        {
            moveSpeed = Mathf.Lerp(startValue, desiredMoveSpeed, time / difference);

            if (OnSlope())
            {
                float slopeAngle = Vector3.Angle(Vector3.up, slopeHit.normal);
                float slopeAngleIncrease = 1 + (slopeAngle / 90f);

                time += Time.deltaTime * speedIncreaseMultiplier * slopeIncreaseMultiplier * slopeAngleIncrease;
            }
            else
            {
                time += Time.deltaTime * speedIncreaseMultiplier;
            }

            yield return null;
        }

        moveSpeed = desiredMoveSpeed;
        speedLerpRoutine = null;
    }

    private void MovePlayer()
    {
        moveDirection = orientation.forward * verticalInput + orientation.right * horizontalInput;

        bool onSlope = OnSlope() && !exitingSlope;

        if (onSlope)
        {
            if (!sliding)
                rb.AddForce(GetSlopeMoveDirection(moveDirection) * EffectiveSpeed * 20f, ForceMode.Force);

            if (sliding)
            {
                Vector3 slopeGravity = Vector3.ProjectOnPlane(Physics.gravity * gravityMultiplier, slopeHit.normal);
                bool movingUphill = Vector3.Dot(rb.linearVelocity, slopeGravity) < 0f;
                float gravityScale = movingUphill ? uphillGravityScale : slopeGravityScale;
                rb.AddForce(slopeGravity * gravityScale, ForceMode.Acceleration);
            }

            if (Vector3.Dot(rb.linearVelocity, slopeHit.normal) > 0.1f)
                rb.AddForce(-slopeHit.normal * slopeStickForce, ForceMode.Force);
        }
        else if (grounded)
        {
            rb.AddForce(moveDirection.normalized * EffectiveSpeed * 10f, ForceMode.Force);
        }
        else
        {
            rb.AddForce(moveDirection.normalized * EffectiveSpeed * 10f * airMultiplier, ForceMode.Force);
        }

        if (!wallrunning) rb.useGravity = !onSlope;
    }

    // external impulses (wall jumps, launches) raise the cap temporarily so SpeedControl doesn't clip them
    public void SetSpeedCap(float cap)
    {
        boostCap = Mathf.Max(boostCap, cap);
    }

    private void DecayBoostCap()
    {
        boostCap = Mathf.MoveTowards(boostCap, 0f, boostDecay * Time.deltaTime);
    }

    private void SpeedControl()
    {
        float maxSpeed = Mathf.Max(EffectiveSpeed, boostCap);

        if (OnSlope() && !exitingSlope)
        {
            if (rb.linearVelocity.magnitude > maxSpeed)
                rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
        }
        else
        {
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

            if (flatVel.magnitude > maxSpeed)
            {
                Vector3 limitedVel = flatVel.normalized * maxSpeed;
                rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
            }
        }
    }

    private void Jump()
    {
        exitingSlope = true;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);
        OnJumped?.Invoke();
    }

    private void ResetJump()
    {
        readyToJump = true;
        exitingSlope = false;
    }

    private void ApplyGravityModifiers()
    {
        // extra gravity only when normal gravity is on
        if (rb.useGravity)
            rb.AddForce(Physics.gravity * (gravityMultiplier - 1f), ForceMode.Acceleration);
    }

    public bool OnSlope()
    {
        if (!grounded) return false;

        float angle = Vector3.Angle(Vector3.up, slopeHit.normal);
        return angle > 0.1f && angle <= maxSlopeAngle;
    }

    public Vector3 GetSlopeMoveDirection(Vector3 direction)
    {
        return Vector3.ProjectOnPlane(direction, slopeHit.normal).normalized;
    }

    public void Launch(float force)
    {
        exitingSlope = true;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * force, ForceMode.Impulse);

        CancelInvoke(nameof(ResetJump));
        Invoke(nameof(ResetJump), jumpCooldown);
    }

    private void OnDrawGizmosSelected()
    {
        float castDistance = playerHeight * 0.5f - groundCheckRadius + groundCheckDistance;
        Gizmos.color = grounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.down * castDistance, groundCheckRadius);
    }
}