using TMPro;
using UnityEngine;

public class InteractPromptUI : MonoBehaviour
{
    public static InteractPromptUI Instance { get; private set; }

    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;

    private Object currentOwner;
    private bool wantsVisible;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (promptRoot != null)
            promptRoot.SetActive(false);
    }

    private void LateUpdate()
    {
        if (promptRoot != null)
            promptRoot.SetActive(wantsVisible && Time.timeScale > 0f);
    }

    public static void Show(Object owner, string message)
    {
        if (Instance == null || owner == null) return;

        Instance.currentOwner = owner;
        Instance.wantsVisible = true;

        if (Instance.promptText != null)
            Instance.promptText.text = message;
    }

    public static void Hide(Object owner)
    {
        if (Instance == null || Instance.currentOwner != owner) return;

        Instance.currentOwner = null;
        Instance.wantsVisible = false;
    }
}