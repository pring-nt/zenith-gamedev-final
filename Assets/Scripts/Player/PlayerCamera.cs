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

    private void Awake()
    {
        cam = GetComponent<Camera>();
        currentFov = cam.fieldOfView;
        targetFov = currentFov;
    }

    private void Start()
    {
        SetCursorLocked(true);
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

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

        cam.fieldOfView = currentFov - zoom;
        transform.localRotation = Quaternion.Euler(0f, 0f, tilt + damageRoll);
    }

    public void DoFov(float endValue)
    {
        targetFov = endValue;
    }

    public void SetZoom(float amount)
    {
        targetZoom = amount;
    }

    public void DoTilt(float zTilt)
    {
        targetTilt = zTilt;
    }

    public void DoDamageKick(float strength, float duration)
    {
        damageRoll = strength;
        damageDecayRate = 4f / Mathf.Max(duration, 0.01f);
    }
}