using UnityEngine;
using UnityEngine.InputSystem;

public class MovementDebug : MonoBehaviour
{
    private PlayerMovement pm;
    private Rigidbody rb;

    private void Start()
    {
        pm = GetComponent<PlayerMovement>();
        rb = GetComponent<Rigidbody>();
    }

    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 28 };
        style.normal.textColor = Color.white;

        Keyboard kb = Keyboard.current;

        GUILayout.Label($"keyboard: {kb != null}  W pressed: {kb != null && kb.wKey.isPressed}", style);
        GUILayout.Label($"timeScale: {Time.timeScale}  grounded: {pm.Grounded}  state: {pm.state}", style);
        GUILayout.Label($"moveSpeed: {pm.moveSpeed}  velocity: {rb.linearVelocity}", style);
        GUILayout.Label($"kinematic: {rb.isKinematic}  constraints: {rb.constraints}", style);
        GUILayout.Label($"useGravity: {rb.useGravity}  sliding: {pm.sliding}  crouching: {pm.crouching}  speed: {rb.linearVelocity.magnitude:F2}", style);
    }
}