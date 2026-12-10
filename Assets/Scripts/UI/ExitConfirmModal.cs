using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ExitConfirmModal : MonoBehaviour
{
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private Action onConfirmCallback;
    private Action onCancelCallback;

    private void Awake()
    {
        if (confirmButton != null)
            confirmButton.onClick.AddListener(Confirm);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(Cancel);
    }

    public void Open(Action onConfirm, Action onCancel = null, string message = null)
    {
        onConfirmCallback = onConfirm;
        onCancelCallback = onCancel;

        if (messageText != null && !string.IsNullOrEmpty(message))
            messageText.text = message;

        gameObject.SetActive(true);
    }

    public void Confirm()
    {
        gameObject.SetActive(false);
        Action cb = onConfirmCallback;
        onConfirmCallback = null;
        onCancelCallback = null;
        cb?.Invoke();
    }

    public void Cancel()
    {
        gameObject.SetActive(false);
        Action cb = onCancelCallback;
        onConfirmCallback = null;
        onCancelCallback = null;
        cb?.Invoke();
    }

    public static void QuitApplication()
    {
        GameSettings.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}