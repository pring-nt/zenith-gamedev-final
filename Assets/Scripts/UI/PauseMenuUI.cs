using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("References (Auto-Found If Empty)")]
    [SerializeField] private PlayerCamera playerCamera;

    [Header("Panels")]
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private GameObject pauseButtonsPanel;
    [SerializeField] private SettingsMenuUI settingsMenu;
    [SerializeField] private ExitConfirmModal exitConfirmModal;

    public bool IsPaused { get; private set; }
    public bool CanPause { get; set; } = true;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = FindAnyObjectByType<PlayerCamera>();

        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(false);

        if (exitConfirmModal != null)
            exitConfirmModal.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (settingsMenu != null)
            settingsMenu.onBack.AddListener(ShowPauseButtons);
    }

    private void OnDisable()
    {
        if (settingsMenu != null)
            settingsMenu.onBack.RemoveListener(ShowPauseButtons);
    }

    private void OnDestroy()
    {
        if (IsPaused)
            Time.timeScale = 1f;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame)
            return;

        if (!IsPaused)
        {
            if (CanPause)
                Pause();
            return;
        }

        if (exitConfirmModal != null && exitConfirmModal.gameObject.activeSelf)
            exitConfirmModal.Cancel();
        else if (settingsMenu != null && settingsMenu.gameObject.activeSelf)
            settingsMenu.Close();
        else
            Resume();
    }

    public void Pause()
    {
        if (IsPaused) return;

        IsPaused = true;
        Time.timeScale = 0f;

        if (playerCamera != null)
            playerCamera.SetCursorLocked(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (pauseRoot != null)
            pauseRoot.SetActive(true);

        ShowPauseButtons();
    }

    public void Resume()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(false);

        if (exitConfirmModal != null)
            exitConfirmModal.gameObject.SetActive(false);

        if (pauseRoot != null)
            pauseRoot.SetActive(false);

        if (playerCamera != null)
            playerCamera.SetCursorLocked(true);
    }

    public void OpenSettings()
    {
        if (pauseButtonsPanel != null)
            pauseButtonsPanel.SetActive(false);

        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(true);
    }

    public void ReturnToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        GameSettings.Save();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void RequestQuit()
    {
        if (exitConfirmModal == null)
        {
            ExitConfirmModal.QuitApplication();
            return;
        }

        if (pauseButtonsPanel != null)
            pauseButtonsPanel.SetActive(false);

        exitConfirmModal.Open(
            ExitConfirmModal.QuitApplication,
            ShowPauseButtons,
            "Quit to Desktop?");
    }

    public void ShowPauseButtons()
    {
        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(false);

        if (exitConfirmModal != null)
            exitConfirmModal.gameObject.SetActive(false);

        if (pauseButtonsPanel != null)
            pauseButtonsPanel.SetActive(true);
    }
}