using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCamera : MonoBehaviour
{
    public float sensX;
    public float sensY;

    public Transform orientation;
    public Transform camHolder;

    [Header("Smoothing")]
    public float zoomSmoothing = 10f;
    public float fovSmoothing = 8f;
    public float tiltSmoothing = 8f;

    [Header("Damage Kick")]
    public float damageKickStrength = 8f;
    public float damageKickDuration = 0.25f;

    [Header("Action View Bob")]
    public float punchSnappiness = 18f;
    public float punchReturnSpeed = 9f;
    public float swingBobStrength = 0.7f;
    public float parryBobStrength = 1.6f;
    public float parryZoomKick = 10f;

    [Header("Movement View Bob (Optional)")]
    public bool enableMoveBob = true;
    public PlayerMovement playerMovement;
    public float moveBobFrequency = 11f;
    public float moveBobVertical = 0.04f;
    public float moveBobHorizontal = 0.025f;
    public float moveBobRoll = 0.6f;

    private float xRotation;
    private float yRotation;

    private Camera cam;

    private float currentFov;
    private float targetFov;
    private float zoom;
    private float targetZoom;
    private float tilt;
    private float targetTilt;

    private float damageRoll;
    private float damageDecayRate;

    private Vector3 baseLocalPos;
    private Vector3 punchRot;
    private Vector3 punchPos;
    private Vector3 punchTargetRot;
    private Vector3 punchTargetPos;

    private Rigidbody playerRb;
    private float moveBobTimer;
    private Vector3 moveBobPos;
    private float moveBobCurrentRoll;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        currentFov = cam.fieldOfView;
        targetFov = currentFov;
        baseLocalPos = transform.localPosition;
    }

    private void Start()
    {
        SetCursorLocked(true);

        if (orientation != null)
            yRotation = orientation.eulerAngles.y;
        else if (camHolder != null)
            yRotation = camHolder.eulerAngles.y;

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        if (playerMovement != null)
            playerRb = playerMovement.GetComponent<Rigidbody>();
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void Update()
    {
        Mouse mouse = Mouse.current;
        if (Time.timeScale == 0f || mouse == null)
            return;

        Vector2 mouseDelta = mouse.delta.ReadValue();

        float mouseX = mouseDelta.x * sensX * 0.01f;
        float mouseY = mouseDelta.y * sensY * 0.01f;

        yRotation += mouseX;
        xRotation -= mouseY;

        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        camHolder.rotation = Quaternion.Euler(xRotation, yRotation, 0);
        orientation.rotation = Quaternion.Euler(0, yRotation, 0);
    }

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;

        currentFov = Mathf.Lerp(currentFov, targetFov, fovSmoothing * dt);
        zoom = Mathf.Lerp(zoom, targetZoom, zoomSmoothing * dt);
        tilt = Mathf.Lerp(tilt, targetTilt, tiltSmoothing * dt);
        damageRoll = Mathf.Lerp(damageRoll, 0f, damageDecayRate * dt);

        punchTargetRot = Vector3.Lerp(punchTargetRot, Vector3.zero, punchReturnSpeed * dt);
        punchTargetPos = Vector3.Lerp(punchTargetPos, Vector3.zero, punchReturnSpeed * dt);

        punchRot = Vector3.Lerp(punchRot, punchTargetRot, punchSnappiness * dt);
        punchPos = Vector3.Lerp(punchPos, punchTargetPos, punchSnappiness * dt);

        UpdateMoveBob(dt);

        cam.fieldOfView = currentFov - zoom;
        transform.localPosition = baseLocalPos + punchPos + moveBobPos;
        transform.localRotation = Quaternion.Euler(
            punchRot.x,
            punchRot.y,
            tilt + damageRoll + punchRot.z + moveBobCurrentRoll);
    }

    public void SetSensitivity(float sensitivity)
    {
        sensX = sensitivity;
        sensY = sensitivity;
    }

    private void UpdateMoveBob(float dt)
    {
        bool shouldBob = enableMoveBob && playerMovement != null && playerRb != null
            && playerMovement.Grounded && !playerMovement.sliding && !playerMovement.wallrunning;

        float flatSpeed = shouldBob
            ? new Vector3(playerRb.linearVelocity.x, 0f, playerRb.linearVelocity.z).magnitude
            : 0f;

        if (shouldBob && flatSpeed > 1f)
        {
            float speedFactor = Mathf.Clamp01(flatSpeed / Mathf.Max(playerMovement.sprintSpeed, 1f));
            moveBobTimer += Time.deltaTime * moveBobFrequency * Mathf.Lerp(0.75f, 1.15f, speedFactor);

            Vector3 targetPos = new Vector3(
                Mathf.Sin(moveBobTimer) * moveBobHorizontal * speedFactor,
                Mathf.Abs(Mathf.Cos(moveBobTimer)) * moveBobVertical * speedFactor,
                0f);
            float targetRoll = Mathf.Sin(moveBobTimer) * moveBobRoll * speedFactor;

            moveBobPos = Vector3.Lerp(moveBobPos, targetPos, 12f * dt);
            moveBobCurrentRoll = Mathf.Lerp(moveBobCurrentRoll, targetRoll, 12f * dt);
        }
        else
        {
            moveBobTimer = 0f;
            moveBobPos = Vector3.Lerp(moveBobPos, Vector3.zero, 10f * dt);
            moveBobCurrentRoll = Mathf.Lerp(moveBobCurrentRoll, 0f, 10f * dt);
        }
    }

    public void DoFov(float endValue) => targetFov = endValue;
    public void SetZoom(float amount) => targetZoom = amount;
    public void DoTilt(float zTilt) => targetTilt = zTilt;

    public void DoDamageKick(float strength, float duration)
    {
        damageRoll = strength;
        damageDecayRate = 4f / Mathf.Max(duration, 0.01f);
    }

    public void TriggerDamageKick()
    {
        float sign = Random.value < 0.5f ? -1f : 1f;
        DoDamageKick(damageKickStrength * sign, damageKickDuration);
    }

    public void AddCameraPunch(Vector3 rotEuler, Vector3 posOffset, float instantFraction = 0f)
    {
        punchTargetRot += rotEuler;
        punchTargetPos += posOffset;

        if (instantFraction > 0f)
        {
            punchRot += rotEuler * instantFraction;
            punchPos += posOffset * instantFraction;
        }
    }

    public void DoSwingBob(int swingIndex)
    {
        Vector3 rot;
        Vector3 pos;

        if (swingIndex == 0)
        {
            rot = new Vector3(1.2f, 1.5f, -2.5f);
            pos = new Vector3(0.025f, -0.02f, 0.03f);
        }
        else if (swingIndex == 1)
        {
            rot = new Vector3(1.2f, -1.5f, 2.5f);
            pos = new Vector3(-0.025f, -0.02f, 0.03f);
        }
        else
        {
            rot = new Vector3(3f, 0f, 0f);
            pos = new Vector3(0f, -0.045f, 0.035f);
        }

        AddCameraPunch(rot * swingBobStrength, pos * swingBobStrength);
    }

    public void DoHitKick()
    {
        AddCameraPunch(
            new Vector3(1.5f, Random.Range(-1f, 1f), Random.Range(-2f, 2f)),
            new Vector3(0f, 0f, -0.03f));
    }

    public void DoPogoBob()
    {
        AddCameraPunch(new Vector3(-3.5f, 0f, 0f), new Vector3(0f, 0.055f, 0f));
    }

    public void DoParryAttemptBob()
    {
        AddCameraPunch(new Vector3(-1f, 0f, 1.8f), new Vector3(0f, 0.015f, -0.02f));
    }

    public void DoParrySuccessKick()
    {
        zoom += parryZoomKick;
        AddCameraPunch(
            new Vector3(-3.5f, 0f, 5f) * parryBobStrength,
            new Vector3(0f, 0f, -0.075f) * parryBobStrength,
            instantFraction: 0.5f);
    }

    public void SetLookRotation(float yaw, float pitch = 0f)
    {
        yRotation = yaw;
        xRotation = Mathf.Clamp(pitch, -90f, 90f);

        if (camHolder != null)
            camHolder.rotation = Quaternion.Euler(xRotation, yRotation, 0f);
        if (orientation != null)
            orientation.rotation = Quaternion.Euler(0f, yRotation, 0f);
    }
}