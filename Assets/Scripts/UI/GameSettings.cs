using UnityEngine;
using UnityEngine.Audio;

public static class GameSettings
{
    private const string KeySensitivity = "Settings_Sensitivity";
    private const string KeyFov = "Settings_BaseFov";
    private const string KeyMasterVol = "Settings_MasterVol";
    private const string KeySfxVol = "Settings_SfxVol";
    private const string KeyMusicVol = "Settings_MusicVol";
    private const string KeyFullscreen = "Settings_Fullscreen";
    private const string KeyResWidth = "Settings_ResWidth";
    private const string KeyResHeight = "Settings_ResHeight";

    public const string MixerMasterParam = "MasterVolume";
    public const string MixerSfxParam = "SFXVolume";
    public const string MixerMusicParam = "MusicVolume";

    public const float DefaultSensitivity = 110f;
    public const float DefaultFov = 90f;
    public const float DefaultMasterVol = 0.85f;
    public const float DefaultSfxVol = 1f;
    public const float DefaultMusicVol = 0.75f;
    public const bool DefaultFullscreen = true;

    public static float Sensitivity
    {
        get => PlayerPrefs.GetFloat(KeySensitivity, DefaultSensitivity);
        set => PlayerPrefs.SetFloat(KeySensitivity, value);
    }

    public static float BaseFov
    {
        get => PlayerPrefs.GetFloat(KeyFov, DefaultFov);
        set => PlayerPrefs.SetFloat(KeyFov, value);
    }

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(KeyMasterVol, DefaultMasterVol);
        set => PlayerPrefs.SetFloat(KeyMasterVol, Mathf.Clamp01(value));
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(KeySfxVol, DefaultSfxVol);
        set => PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value));
    }

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(KeyMusicVol, DefaultMusicVol);
        set => PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value));
    }

    public static bool Fullscreen
    {
        get => PlayerPrefs.GetInt(KeyFullscreen, DefaultFullscreen ? 1 : 0) == 1;
        set => PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
    }

    public static int ResolutionWidth
    {
        get => PlayerPrefs.GetInt(KeyResWidth, Screen.currentResolution.width);
        set => PlayerPrefs.SetInt(KeyResWidth, value);
    }

    public static int ResolutionHeight
    {
        get => PlayerPrefs.GetInt(KeyResHeight, Screen.currentResolution.height);
        set => PlayerPrefs.SetInt(KeyResHeight, value);
    }

    public static void ApplyAll(AudioMixer mixer, PlayerCamera playerCam, PlayerMovement playerMovement)
    {
        ApplyGameplay(playerCam, playerMovement);
        ApplyAudio(mixer);
        ApplyDisplay();
    }

    public static void ApplyGameplay(PlayerCamera playerCam, PlayerMovement playerMovement)
    {
        if (playerCam != null)
            playerCam.SetSensitivity(Sensitivity);

        if (playerMovement != null)
            playerMovement.SetBaseFov(BaseFov);
    }

    public static void ApplyAudio(AudioMixer mixer)
    {
        if (mixer != null)
        {
            mixer.SetFloat(MixerMasterParam, LinearToDecibels(MasterVolume));
            mixer.SetFloat(MixerSfxParam, LinearToDecibels(SfxVolume));
            mixer.SetFloat(MixerMusicParam, LinearToDecibels(MusicVolume));
        }
        else
        {
            AudioListener.volume = MasterVolume;
        }
    }

    public static void ApplyDisplay()
    {
        FullScreenMode mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(ResolutionWidth, ResolutionHeight, mode);
    }

    public static void ResetToDefaults()
    {
        Sensitivity = DefaultSensitivity;
        BaseFov = DefaultFov;
        MasterVolume = DefaultMasterVol;
        SfxVolume = DefaultSfxVol;
        MusicVolume = DefaultMusicVol;
        Fullscreen = DefaultFullscreen;
        ResolutionWidth = Screen.currentResolution.width;
        ResolutionHeight = Screen.currentResolution.height;
        PlayerPrefs.Save();
    }

    public static void Save() => PlayerPrefs.Save();

    private static float LinearToDecibels(float linear)
    {
        return linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
    }
}