using UnityEngine;

public class PlayerStance : MonoBehaviour
{
    [Header("References")]
    public CapsuleCollider capsule;
    public Transform cameraPos;

    [Header("Smoothing")]
    public float cameraLowerSpeed = 12f;

    private float standHeight;
    private Vector3 standCenter;
    private float standCameraY;
    private float targetScale = 1f;
    private float currentScale = 1f;

    private void Awake()
    {
        standHeight = capsule.height;
        standCenter = capsule.center;
        standCameraY = cameraPos.localPosition.y;
    }

    // keeps the feet fixed: the collider shrinks from the top, and the camera drops by the same amount
    public void SetStance(float heightScale)
    {
        targetScale = heightScale;

        float height = standHeight * heightScale;
        capsule.height = height;
        capsule.center = new Vector3(standCenter.x, standCenter.y - (standHeight - height) * 0.5f, standCenter.z);
    }

    private void LateUpdate()
    {
        currentScale = Mathf.Lerp(currentScale, targetScale, cameraLowerSpeed * Time.unscaledDeltaTime);

        Vector3 pos = cameraPos.localPosition;
        pos.y = standCameraY - standHeight * (1f - currentScale);
        cameraPos.localPosition = pos;
    }
}