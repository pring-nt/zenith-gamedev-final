using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(PlayerInput))]
public class WallRunning : MonoBehaviour
{
    [Header("Wallrunning")]
    public LayerMask whatIsWall;
    public LayerMask whatIsGround;
    public float wallRunForce;
    public float wallJumpUpForce;
    public float wallJumpSideForce;
    public float wallClimbSpeed;
    public float maxWallRunTime;
    public event System.Action OnWallJumped;
    private float wallRunTimer;

    private bool upwardsRunning;
    private bool downwardsRunning;
    private float horizontalInput;
    private float verticalInput;

    [Header("Detection")]
    public float wallCheckDistance;
    public float minJumpHeight;
    private RaycastHit leftWallHit;
    private RaycastHit rightWallHit;
    private bool wallLeft;
    private bool wallRight;

    [Header("Exiting")]
    public float exitWallTime;
    private bool exitingWall;
    private float exitWallTimer;

    [Header("Wall Reuse")]
    public float resetWallTime = 2f;   // 0 = only reset on landing
    private float resetWallTimer;
    private Transform lastWall;
    private Transform currentWall;
    private bool usingRightWall;

    [Header("Gravity")]
    public bool useGravity;
    public float gravityCounterForce;

    [Header("References")]
    public Transform orientation;
    public PlayerCamera cam;
    private PlayerMovement pm;
    private PlayerInput input;
    private Rigidbody rb;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        input = GetComponent<PlayerInput>();
    }

    private void Update()
    {
        CheckForWall();
        StateMachine();
    }

    private void FixedUpdate()
    {
        if (pm.wallrunning)
            WallRunningMovement();
    }

    public void ResetWall()
    {
        if (pm.wallrunning)
        {
            StopWallRun();
            exitingWall = true;
            exitWallTimer = exitWallTime;
        }

        lastWall = null;
        resetWallTimer = 0f;
    }

    private void CheckForWall()
    {
        wallRight = Physics.Raycast(transform.position, orientation.right, out rightWallHit, wallCheckDistance, whatIsWall, QueryTriggerInteraction.Ignore);
        wallLeft = Physics.Raycast(transform.position, -orientation.right, out leftWallHit, wallCheckDistance, whatIsWall, QueryTriggerInteraction.Ignore);
    }

    private bool AboveGround()
    {
        return !Physics.Raycast(transform.position, Vector3.down, minJumpHeight, whatIsGround, QueryTriggerInteraction.Ignore);
    }

    // picks a wall that isn't the one we just ran on (handles corridors with walls on both sides)
    private bool FindUsableWall()
    {
        if (wallRight && rightWallHit.transform != lastWall)
        {
            currentWall = rightWallHit.transform;
            usingRightWall = true;
            return true;
        }

        if (wallLeft && leftWallHit.transform != lastWall)
        {
            currentWall = leftWallHit.transform;
            usingRightWall = false;
            return true;
        }

        return false;
    }

    private void StateMachine()
    {
        horizontalInput = input.Move.x;
        verticalInput = input.Move.y;

        upwardsRunning = input.SprintHeld;
        downwardsRunning = input.CrouchHeld;

        UpdateWallReset();

        // keep the wall we're already on; only look for a new one when not wall running
        bool hasWall = pm.wallrunning
            ? (usingRightWall ? wallRight : wallLeft)
            : FindUsableWall();

        if (hasWall && verticalInput > 0 && AboveGround() && !exitingWall)
        {
            if (!pm.wallrunning)
                StartWallRun();

            if (wallRunTimer > 0)
                wallRunTimer -= Time.deltaTime;

            if (wallRunTimer <= 0 && pm.wallrunning)
            {
                exitingWall = true;
                exitWallTimer = exitWallTime;
            }

            if (input.JumpPressed)
                WallJump();
        }
        else if (exitingWall)
        {
            if (pm.wallrunning)
                StopWallRun();

            if (exitWallTimer > 0)
                exitWallTimer -= Time.deltaTime;

            if (exitWallTimer <= 0)
                exitingWall = false;
        }
        else
        {
            if (pm.wallrunning)
                StopWallRun();
        }
    }

    private void UpdateWallReset()
    {
        if (pm.Grounded)
        {
            lastWall = null;
            return;
        }

        if (!pm.wallrunning && resetWallTime > 0 && resetWallTimer > 0)
        {
            resetWallTimer -= Time.deltaTime;

            if (resetWallTimer <= 0)
                lastWall = null;
        }
    }

    private void StartWallRun()
    {
        pm.wallrunning = true;
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        wallRunTimer = maxWallRunTime;

        cam.DoFov(pm.CurrentSprintFov);
        cam.DoTilt(usingRightWall ? 3f : -3f);
    }

    private void WallRunningMovement()
    {
        rb.useGravity = useGravity;

        Vector3 wallNormal = usingRightWall ? rightWallHit.normal : leftWallHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, transform.up);

        if ((orientation.forward - wallForward).magnitude > (orientation.forward - -wallForward).magnitude)
            wallForward = -wallForward;

        rb.AddForce(wallForward * wallRunForce, ForceMode.Force);

        if (upwardsRunning)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, wallClimbSpeed, rb.linearVelocity.z);
        if (downwardsRunning)
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, -wallClimbSpeed, rb.linearVelocity.z);

        // push into the wall unless the player is steering away from it
        if (!(!usingRightWall && horizontalInput > 0) && !(usingRightWall && horizontalInput < 0))
            rb.AddForce(-wallNormal * 100, ForceMode.Force);

        if (useGravity)
            rb.AddForce(transform.up * gravityCounterForce, ForceMode.Force);
    }

    private void StopWallRun()
    {
        pm.wallrunning = false;

        lastWall = currentWall;
        resetWallTimer = resetWallTime;

        cam.DoFov(pm.normalFov);
        cam.DoTilt(0f);
    }

    private void WallJump()
    {
        exitingWall = true;
        exitWallTimer = exitWallTime;

        Vector3 wallNormal = usingRightWall ? rightWallHit.normal : leftWallHit.normal;
        Vector3 forceToApply = transform.up * wallJumpUpForce + wallNormal * wallJumpSideForce;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(forceToApply, ForceMode.Impulse);

        Vector3 resultingVelocity = rb.linearVelocity + forceToApply / rb.mass;
        pm.SetSpeedCap(new Vector3(resultingVelocity.x, 0f, resultingVelocity.z).magnitude);
        OnWallJumped?.Invoke();
    }
}