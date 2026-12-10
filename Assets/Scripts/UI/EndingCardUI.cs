using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingCardUI : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;

    private void Awake()
    {
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);

        if (quitButton != null)
            quitButton.onClick.AddListener(ExitConfirmModal.QuitApplication);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        GameSettings.Save();
        SceneManager.LoadScene(mainMenuSceneName);
    }
}