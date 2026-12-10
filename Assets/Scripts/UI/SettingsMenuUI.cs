using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsMenuUI : MonoBehaviour
{
    [Header("Targets")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private PlayerCamera playerCamera;
    [SerializeField] private PlayerMovement playerMovement;

    [Header("Gameplay Controls")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;
    [SerializeField] private Slider fovSlider;
    [SerializeField] private TMP_Text fovValueText;

    [Header("Audio Controls")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValueText;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_Text sfxVolumeValueText;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_Text musicVolumeValueText;

    [Header("Display Controls")]
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    [Header("Events")]
    public UnityEngine.Events.UnityEvent onBack;

    private readonly List<Resolution> uniqueResolutions = new List<Resolution>();

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = FindAnyObjectByType<PlayerCamera>();

        if (playerMovement == null)
            playerMovement = FindAnyObjectByType<PlayerMovement>();

        PopulateResolutions();
        RegisterListeners();
    }

    private void OnEnable()
    {
        SyncUIFromSettings();
    }

    private void OnDisable()
    {
        GameSettings.Save();
    }

    public void ResetDefaults()
    {
        GameSettings.ResetToDefaults();
        GameSettings.ApplyAll(audioMixer, playerCamera, playerMovement);
        SyncUIFromSettings();
    }

    private void PopulateResolutions()
    {
        if (resolutionDropdown == null) return;

        uniqueResolutions.Clear();
        List<string> options = new List<string>();

        foreach (Resolution res in Screen.resolutions)
        {
            bool duplicate = false;
            for (int i = 0; i < uniqueResolutions.Count; i++)
            {
                if (uniqueResolutions[i].width == res.width && uniqueResolutions[i].height == res.height)
                {
                    duplicate = true;
                    break;
                }
            }

            if (duplicate) continue;

            uniqueResolutions.Add(res);
            options.Add($"{res.width} x {res.height}");
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
    }

    private void RegisterListeners()
    {
        if (sensitivitySlider != null)
            sensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);

        if (fovSlider != null)
            fovSlider.onValueChanged.AddListener(OnFovChanged);

        if (masterVolumeSlider != null)
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);

        if (resolutionDropdown != null)
            resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
    }

    private void SyncUIFromSettings()
    {
        if (sensitivitySlider != null)
        {
            sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
            UpdateValueLabel(sensitivityValueText, $"{GameSettings.Sensitivity:F1}");
        }

        if (fovSlider != null)
        {
            fovSlider.SetValueWithoutNotify(GameSettings.BaseFov);
            UpdateValueLabel(fovValueText, $"{Mathf.RoundToInt(GameSettings.BaseFov)}");
        }

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            UpdateValueLabel(masterVolumeValueText, $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%");
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            UpdateValueLabel(sfxVolumeValueText, $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100f)}%");
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            UpdateValueLabel(musicVolumeValueText, $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%");
        }

        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);

        if (resolutionDropdown != null && uniqueResolutions.Count > 0)
        {
            int targetW = GameSettings.ResolutionWidth;
            int targetH = GameSettings.ResolutionHeight;
            int matchIndex = uniqueResolutions.Count - 1;

            for (int i = 0; i < uniqueResolutions.Count; i++)
            {
                if (uniqueResolutions[i].width == targetW && uniqueResolutions[i].height == targetH)
                {
                    matchIndex = i;
                    break;
                }
            }

            resolutionDropdown.SetValueWithoutNotify(matchIndex);
            resolutionDropdown.RefreshShownValue();
        }
    }

    private void OnSensitivityChanged(float value)
    {
        GameSettings.Sensitivity = value;
        GameSettings.ApplyGameplay(playerCamera, playerMovement);
        UpdateValueLabel(sensitivityValueText, $"{value:F1}");
    }

    private void OnFovChanged(float value)
    {
        GameSettings.BaseFov = value;
        GameSettings.ApplyGameplay(playerCamera, playerMovement);
        UpdateValueLabel(fovValueText, $"{Mathf.RoundToInt(value)}");
    }

    private void OnMasterVolumeChanged(float value)
    {
        GameSettings.MasterVolume = value;
        GameSettings.ApplyAudio(audioMixer);
        UpdateValueLabel(masterVolumeValueText, $"{Mathf.RoundToInt(value * 100f)}%");
    }

    private void OnSfxVolumeChanged(float value)
    {
        GameSettings.SfxVolume = value;
        GameSettings.ApplyAudio(audioMixer);
        UpdateValueLabel(sfxVolumeValueText, $"{Mathf.RoundToInt(value * 100f)}%");
    }

    private void OnMusicVolumeChanged(float value)
    {
        GameSettings.MusicVolume = value;
        GameSettings.ApplyAudio(audioMixer);
        UpdateValueLabel(musicVolumeValueText, $"{Mathf.RoundToInt(value * 100f)}%");
    }

    private void OnFullscreenChanged(bool isFullscreen)
    {
        GameSettings.Fullscreen = isFullscreen;
        GameSettings.ApplyDisplay();
    }

    private void OnResolutionChanged(int index)
    {
        if (index < 0 || index >= uniqueResolutions.Count) return;

        Resolution res = uniqueResolutions[index];
        GameSettings.ResolutionWidth = res.width;
        GameSettings.ResolutionHeight = res.height;
        GameSettings.ApplyDisplay();
    }

    private static void UpdateValueLabel(TMP_Text label, string text)
    {
        if (label != null)
            label.text = text;
    }

    public void Close()
    {
        gameObject.SetActive(false);
        onBack?.Invoke();
    }
}