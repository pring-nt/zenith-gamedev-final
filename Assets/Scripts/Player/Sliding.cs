using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(PlayerInput), typeof(PlayerStance))]
public class Sliding : MonoBehaviour
{
    [Header("References")]
    public Transform orientation;
    private Rigidbody rb;
    private PlayerMovement pm;
    private PlayerInput input;
    private PlayerStance stance;

    [Header("Sliding")]
    public float maxSlideTime;
    public float slideForce;
    private float slideTimer;

    public float slideYScale;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        pm = GetComponent<PlayerMovement>();
        input = GetComponent<PlayerInput>();
        stance = GetComponent<PlayerStance>();
    }

    private void Update()
    {
        if (input.CrouchPressed && input.Move != Vector2.zero)
        {
            StartSlide();
        }

        if (pm.sliding && !input.CrouchHeld)
        {
            StopSlide();
        }
    }

    private void FixedUpdate()
    {
        if (pm.sliding)
        {
            SlidingMovement();
        }
    }

    private void StartSlide()
    {
        pm.sliding = true;

        stance.SetStance(slideYScale);
        if (pm.Grounded)
            rb.AddForce(Vector3.down * 5f, ForceMode.Impulse);

        slideTimer = maxSlideTime;
    }

    private void SlidingMovement()
    {
        Vector3 inputDirection = orientation.forward * input.Move.y + orientation.right * input.Move.x;

        bool climbing = pm.OnSlope() && rb.linearVelocity.y > 0.1f;

        if (!pm.OnSlope() || rb.linearVelocity.y > -0.1f)
        {
            if (!climbing)
                rb.AddForce(inputDirection.normalized * slideForce, ForceMode.Force);

            slideTimer -= Time.deltaTime;
        }
        else
        {
            rb.AddForce(pm.GetSlopeMoveDirection(inputDirection) * slideForce, ForceMode.Force);
        }

        if (slideTimer <= 0)
        {
            StopSlide();
        }
    }

    private void StopSlide()
    {
        pm.sliding = false;
        stance.SetStance(1f);

        if (input.CrouchHeld)
            pm.StartCrouch();
    }
}