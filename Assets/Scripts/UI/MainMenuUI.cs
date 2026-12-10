using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Level";

    [Header("Panels")]
    [SerializeField] private GameObject mainButtonsPanel;
    [SerializeField] private GameObject titleLogo;
    [SerializeField] private SettingsMenuUI settingsMenu;
    [SerializeField] private ExitConfirmModal exitConfirmModal;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(false);

        if (exitConfirmModal != null)
            exitConfirmModal.gameObject.SetActive(false);

        if (mainButtonsPanel != null)
            SetMainMenuVisible(true); ;
    }

    private void OnEnable()
    {
        if (settingsMenu != null)
            settingsMenu.onBack.AddListener(ShowMainPanel);
    }

    private void OnDisable()
    {
        if (settingsMenu != null)
            settingsMenu.onBack.RemoveListener(ShowMainPanel);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame)
            return;

        if (exitConfirmModal != null && exitConfirmModal.gameObject.activeSelf)
            exitConfirmModal.Cancel();
        else if (settingsMenu != null && settingsMenu.gameObject.activeSelf)
            settingsMenu.Close();
    }

    public void PlayGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OpenSettings()
    {
        if (mainButtonsPanel != null)
            SetMainMenuVisible(false);

        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(true);
    }

    public void RequestQuit()
    {
        if (exitConfirmModal == null)
        {
            ExitConfirmModal.QuitApplication();
            return;
        }

        if (mainButtonsPanel != null)
            SetMainMenuVisible(false);

        exitConfirmModal.Open(
            ExitConfirmModal.QuitApplication,
            ShowMainPanel,
            "Quit Zenith?");
    }

    public void ShowMainPanel()
    {
        if (settingsMenu != null)
            settingsMenu.gameObject.SetActive(false);

        if (exitConfirmModal != null)
            exitConfirmModal.gameObject.SetActive(false);

        if (mainButtonsPanel != null)
            SetMainMenuVisible(true);
    }

    private void SetMainMenuVisible(bool visible)
    {
        if (mainButtonsPanel != null)
            mainButtonsPanel.SetActive(visible);

        if (titleLogo != null)
            titleLogo.SetActive(visible);
    }
}