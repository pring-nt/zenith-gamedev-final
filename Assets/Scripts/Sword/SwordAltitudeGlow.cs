using UnityEngine;

public class SwordAltitudeGlow : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Altitude Range")]
    [SerializeField] private Transform altitudeSource;
    [SerializeField] private float startGlowY = 15f;
    [SerializeField] private float summitGlowY = 120f;
    [SerializeField] private AnimationCurve glowCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Emission")]
    [SerializeField] private Renderer swordRenderer;
    [SerializeField] private Color glowColor = new Color(0.15f, 0.72f, 1f);
    [SerializeField] private float minIntensity = 0.25f;
    [SerializeField] private float maxIntensity = 3.5f;

    [Header("Pulse Near Summit (Optional)")]
    [SerializeField] private float pulseSpeed = 2.5f;
    [SerializeField] private float pulseAmount = 0.2f;

    [Header("Point Light (Optional)")]
    [SerializeField] private Light glowLight;
    [SerializeField] private float minLightIntensity = 0f;
    [SerializeField] private float maxLightIntensity = 1.6f;

    [Header("Hum Audio (Optional)")]
    [SerializeField] private AudioSource humSource;
    [SerializeField] private float maxHumVolume = 0.25f;
    [SerializeField] private Vector2 humPitchRange = new Vector2(0.9f, 1.15f);
    [SerializeField] private bool requireHeldSword = true;

    private SwordController swordController;
    private MaterialPropertyBlock propBlock;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();

        if (swordRenderer == null)
            swordRenderer = GetComponentInChildren<Renderer>();

        swordController = GetComponentInParent<SwordController>();
        if (swordController == null && requireHeldSword)
            swordController = FindAnyObjectByType<SwordController>();

        if (altitudeSource == null)
            altitudeSource = swordController != null ? swordController.transform : transform;

        if (humSource != null)
        {
            humSource.loop = true;
            humSource.playOnAwake = false;
            humSource.volume = 0f;
        }
    }

    private void OnDisable()
    {
        if (humSource != null && humSource.isPlaying)
            humSource.Stop();

        if (glowLight != null)
            glowLight.enabled = false;
    }

    private void Update()
    {
        float y = altitudeSource != null ? altitudeSource.position.y : transform.position.y;
        float rawT = Mathf.InverseLerp(startGlowY, summitGlowY, y);
        float t = glowCurve != null ? glowCurve.Evaluate(rawT) : rawT;

        float pulse = 1f;
        if (t > 0.35f && pulseAmount > 0f)
            pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount * t;

        if (swordRenderer != null)
        {
            float intensity = Mathf.Lerp(minIntensity, maxIntensity, t) * pulse;
            swordRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(EmissionColorId, glowColor * intensity);
            swordRenderer.SetPropertyBlock(propBlock);
        }

        if (glowLight != null)
        {
            bool visible = swordRenderer == null || swordRenderer.enabled;
            glowLight.enabled = visible && t > 0.01f;
            glowLight.intensity = Mathf.Lerp(minLightIntensity, maxLightIntensity, t) * pulse;
        }

        UpdateHumAudio(t);
    }

    private void UpdateHumAudio(float t)
    {
        if (humSource == null || humSource.clip == null) return;

        bool canHum = Time.timeScale > 0f && (!requireHeldSword
            || (swordController != null && swordController.HasSword && swordController.State == SwordController.SwordState.Held));

        float targetVol = canHum ? t * maxHumVolume : 0f;

        if (targetVol > 0.005f)
        {
            if (!humSource.isPlaying)
                humSource.Play();

            humSource.volume = Mathf.MoveTowards(humSource.volume, targetVol, 2f * Time.deltaTime);
            humSource.pitch = Mathf.Lerp(humPitchRange.x, humPitchRange.y, t);
        }
        else if (humSource.isPlaying)
        {
            humSource.volume = Mathf.MoveTowards(humSource.volume, 0f, 3f * Time.deltaTime);
            if (humSource.volume <= 0.001f)
                humSource.Stop();
        }
    }
}