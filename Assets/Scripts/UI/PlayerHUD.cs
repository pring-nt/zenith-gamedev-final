using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHUD : MonoBehaviour
{
    [Header("References (Auto-Found If Empty)")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private SwordController swordController;

    [Header("Health")]
    [SerializeField] private Image healthFillImage;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private float fillLerpSpeed = 12f;

    [Header("Crosshair & Sword Status")]
    [SerializeField] private GameObject crosshair;
    [SerializeField] private GameObject swordHeldIndicator;
    [SerializeField] private GameObject swordFlyingIndicator;

    [Header("Damage Flash (Optional)")]
    [SerializeField] private CanvasGroup damageFlashGroup;
    [SerializeField] private float flashPeakAlpha = 0.35f;
    [SerializeField] private float flashFadeSpeed = 3f;

    private float targetHealthNormalized = 1f;
    private float currentFillNormalized = 1f;

    private void Awake()
    {
        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats>();

        if (swordController == null)
            swordController = FindAnyObjectByType<SwordController>();
    }

    private void OnEnable()
    {
        if (playerStats != null)
        {
            playerStats.onHealthChanged.AddListener(UpdateHealthDisplay);
            playerStats.onDamaged.AddListener(HandleDamaged);
        }
    }

    private void OnDisable()
    {
        if (playerStats != null)
        {
            playerStats.onHealthChanged.RemoveListener(UpdateHealthDisplay);
            playerStats.onDamaged.RemoveListener(HandleDamaged);
        }
    }

    private void Start()
    {
        if (playerStats != null)
        {
            UpdateHealthDisplay(playerStats.CurrentHealth);
            currentFillNormalized = targetHealthNormalized;
            ApplyFill(currentFillNormalized);
        }

        if (damageFlashGroup != null)
            damageFlashGroup.alpha = 0f;
    }

    private void Update()
    {
        if (crosshair != null)
            crosshair.SetActive(Time.timeScale > 0f);

        if (!Mathf.Approximately(currentFillNormalized, targetHealthNormalized))
        {
            currentFillNormalized = Mathf.MoveTowards(
                currentFillNormalized, targetHealthNormalized, fillLerpSpeed * Time.unscaledDeltaTime);
            ApplyFill(currentFillNormalized);
        }

        if (damageFlashGroup != null && damageFlashGroup.alpha > 0f)
            damageFlashGroup.alpha = Mathf.MoveTowards(damageFlashGroup.alpha, 0f, flashFadeSpeed * Time.unscaledDeltaTime);

        UpdateSwordIndicators();
    }

    private void UpdateHealthDisplay(float currentHealth)
    {
        float maxHealth = (playerStats != null && playerStats.data != null) ? playerStats.data.maxHealth : 100f;
        targetHealthNormalized = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        if (healthText != null)
            healthText.text = $"{Mathf.CeilToInt(currentHealth)}";
    }

    private void ApplyFill(float normalized)
    {
        if (healthFillImage != null)
            healthFillImage.fillAmount = normalized;

        if (healthSlider != null)
            healthSlider.value = normalized;
    }

    private void HandleDamaged(float _)
    {
        if (damageFlashGroup != null)
            damageFlashGroup.alpha = flashPeakAlpha;
    }

    private void UpdateSwordIndicators()
    {
        if (swordController == null) return;

        bool hasSword = swordController.HasSword;
        bool flying = hasSword && swordController.State == SwordController.SwordState.Flying;

        if (swordHeldIndicator != null)
            swordHeldIndicator.SetActive(hasSword && !flying);

        if (swordFlyingIndicator != null)
            swordFlyingIndicator.SetActive(flying);
    }
}