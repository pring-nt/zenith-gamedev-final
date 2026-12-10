using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DeathScreenUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("References (Auto-Found If Empty)")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerCamera playerCamera;
    [SerializeField] private PauseMenuUI pauseMenu;
    [SerializeField] private PlayerAudio playerAudio;

    [Header("UI")]
    [SerializeField] private GameObject deathRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private Button respawnButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Quick Respawn (Optional)")]
    [SerializeField] private Key quickRespawnKey = Key.R;
    [SerializeField] private float inputGraceDelay = 0.35f;

    private bool isDeadScreenOpen;
    private float openedUnscaledTime;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        if (playerStats == null) playerStats = FindAnyObjectByType<PlayerStats>();
        if (playerCamera == null) playerCamera = FindAnyObjectByType<PlayerCamera>();
        if (pauseMenu == null) pauseMenu = FindAnyObjectByType<PauseMenuUI>();
        if (playerAudio == null) playerAudio = FindAnyObjectByType<PlayerAudio>();

        if (respawnButton != null)
            respawnButton.onClick.AddListener(Respawn);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);

        if (deathRoot != null)
            deathRoot.SetActive(false);

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    private void Start()
    {
        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.DisableAutoRespawnOnDeath();
    }

    private void OnEnable()
    {
        if (playerStats != null)
            playerStats.onDeath.AddListener(ShowDeathScreen);
    }

    private void OnDisable()
    {
        if (playerStats != null)
            playerStats.onDeath.RemoveListener(ShowDeathScreen);
    }

    private void OnDestroy()
    {
        if (isDeadScreenOpen)
            Time.timeScale = 1f;
    }

    private void Update()
    {
        if (!isDeadScreenOpen) return;
        if (Time.unscaledTime - openedUnscaledTime < inputGraceDelay) return;

        Keyboard kb = Keyboard.current;
        if (kb != null && quickRespawnKey != Key.None && kb[quickRespawnKey].wasPressedThisFrame)
            Respawn();
    }

    public void ShowDeathScreen()
    {
        if (isDeadScreenOpen) return;

        isDeadScreenOpen = true;
        openedUnscaledTime = Time.unscaledTime;
        Time.timeScale = 0f;

        if (pauseMenu != null)
        {
            if (pauseMenu.IsPaused)
                pauseMenu.Resume();

            pauseMenu.CanPause = false;
        }

        if (playerCamera != null)
            playerCamera.SetCursorLocked(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (deathRoot != null)
            deathRoot.SetActive(true);

        if (canvasGroup != null)
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeInRoutine());
        }
    }

    public void Respawn()
    {
        if (!isDeadScreenOpen) return;

        isDeadScreenOpen = false;
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (deathRoot != null)
            deathRoot.SetActive(false);

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;

        Time.timeScale = 1f;

        if (CheckpointManager.Instance != null)
            CheckpointManager.Instance.RespawnPlayer(restoreHealth: true);
        else if (playerStats != null)
            playerStats.ResetStats();

        if (playerAudio != null)
            playerAudio.ResetAudioState();

        if (playerCamera != null)
            playerCamera.SetCursorLocked(true);

        if (pauseMenu != null)
            pauseMenu.CanPause = true;
    }

    public void ReturnToMainMenu()
    {
        isDeadScreenOpen = false;
        Time.timeScale = 1f;
        GameSettings.Save();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private IEnumerator FadeInRoutine()
    {
        canvasGroup.alpha = 0f;
        float elapsed = 0f;
        float duration = Mathf.Max(fadeDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        fadeRoutine = null;
    }
}