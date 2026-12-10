using UnityEngine;
using UnityEngine.Audio;

public class SettingsApplier : MonoBehaviour
{
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private PlayerCamera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;

    private void Start()
    {
        if (playerCamera == null)
            playerCamera = FindAnyObjectByType<PlayerCamera>();

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        GameSettings.ApplyAll(audioMixer, playerCamera, playerMovement);
    }
}