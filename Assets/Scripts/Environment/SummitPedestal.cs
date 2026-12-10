using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class SummitPedestal : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private SwordController swordController;
    [SerializeField] private float interactRange = 2.75f;
    [SerializeField] private string interactMessage = "[E] Place Sword";
    [SerializeField] private string missingSwordMessage = "Requires the Sword";
    [SerializeField] private GameObject interactPrompt;
    [SerializeField] private GameObject missingSwordPrompt;

    [Header("Sword Placement Visual")]
    [SerializeField] private GameObject placedSwordVisual;
    [SerializeField] private Vector3 settleStartOffset = new Vector3(0f, 0.35f, 0f);
    [SerializeField] private float settleDuration = 0.6f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip placeClip;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.9f;

    [Header("Ending Flow")]
    [SerializeField] private float endingDelay = 1.5f;
    [SerializeField] private CanvasGroup titleCardCanvasGroup;
    [SerializeField] private float titleFadeDuration = 1.5f;
    [SerializeField] private bool unlockCursorOnEnding = true;

    public UnityEvent onSwordPlaced;
    public UnityEvent onEndingTriggered;

    private PlayerInput input;
    private PlayerCamera playerCam;
    private bool completed;
    private Vector3 placedTargetLocalPos;

    private void Start()
    {
        if (swordController == null)
            swordController = FindAnyObjectByType<SwordController>();

        if (swordController != null)
            input = swordController.GetComponent<PlayerInput>();

        playerCam = FindAnyObjectByType<PlayerCamera>();

        if (interactPrompt != null) interactPrompt.SetActive(false);
        if (missingSwordPrompt != null) missingSwordPrompt.SetActive(false);

        if (placedSwordVisual != null)
        {
            placedTargetLocalPos = placedSwordVisual.transform.localPosition;
            placedSwordVisual.SetActive(false);
        }

        if (titleCardCanvasGroup != null)
        {
            titleCardCanvasGroup.alpha = 0f;
            titleCardCanvasGroup.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        InteractPromptUI.Hide(this);
    }

    private void Update()
    {
        if (completed || swordController == null || input == null)
            return;

        float sqrDist = (swordController.transform.position - transform.position).sqrMagnitude;
        bool inRange = sqrDist <= interactRange * interactRange;
        bool canPlace = inRange && swordController.HasSword && swordController.State == SwordController.SwordState.Held;

        if (interactPrompt != null)
            interactPrompt.SetActive(canPlace);

        if (missingSwordPrompt != null)
            missingSwordPrompt.SetActive(inRange && !swordController.HasSword);

        if (canPlace)
            InteractPromptUI.Show(this, interactMessage);
        else if (inRange && !swordController.HasSword)
            InteractPromptUI.Show(this, missingSwordMessage);
        else
            InteractPromptUI.Hide(this);

        if (canPlace && input.InteractPressed)
            CompleteSummit();
    }

    private void CompleteSummit()
    {
        completed = true;

        InteractPromptUI.Hide(this);
        if (interactPrompt != null) interactPrompt.SetActive(false);
        if (missingSwordPrompt != null) missingSwordPrompt.SetActive(false);

        swordController.Unequip();

        if (audioSource != null && placeClip != null)
            audioSource.PlayOneShot(placeClip, sfxVolume);

        if (placedSwordVisual != null)
            StartCoroutine(SettleSwordRoutine());

        onSwordPlaced?.Invoke();
        StartCoroutine(EndingSequenceRoutine());
    }

    private IEnumerator SettleSwordRoutine()
    {
        placedSwordVisual.SetActive(true);
        Vector3 startPos = placedTargetLocalPos + settleStartOffset;
        placedSwordVisual.transform.localPosition = startPos;

        float elapsed = 0f;
        float duration = Mathf.Max(settleDuration, 0.01f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            placedSwordVisual.transform.localPosition = Vector3.Lerp(startPos, placedTargetLocalPos, t);
            yield return null;
        }

        placedSwordVisual.transform.localPosition = placedTargetLocalPos;
    }

    private IEnumerator EndingSequenceRoutine()
    {
        if (endingDelay > 0f)
            yield return new WaitForSeconds(endingDelay);

        onEndingTriggered?.Invoke();

        if (unlockCursorOnEnding && playerCam != null)
            playerCam.SetCursorLocked(false);

        if (titleCardCanvasGroup != null)
        {
            titleCardCanvasGroup.gameObject.SetActive(true);
            float elapsed = 0f;
            float duration = Mathf.Max(titleFadeDuration, 0.01f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                titleCardCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            titleCardCanvasGroup.alpha = 1f;
        }
    }
}